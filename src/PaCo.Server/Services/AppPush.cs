using System.Threading.Channels;

namespace PaCo.Server.Services;

/// <summary>A push message as the parent app receives it (server-sent event, JSON).</summary>
public sealed record AppMessage(long Id, string Title, string Body, int Priority, string? Url, string Tags, DateTimeOffset TimeUtc);

/// <summary>
/// Delivers the family's alarms to connected parent apps. Every app holds one open connection (server-sent events);
/// the last messages per family are kept in memory so an app that was offline for a moment (tunnel, phone restart)
/// gets what it missed when it reconnects with the id of the last message it saw.
/// </summary>
public sealed class AppPush(TimeProvider clock)
{
    private const int Keep = 100;
    private readonly object _gate = new();
    private readonly Dictionary<string, LinkedList<AppMessage>> _recent = [];
    private readonly Dictionary<string, List<Channel<AppMessage>>> _subscribers = [];
    // Ids grow across server restarts (milliseconds since 2026), so "since id" never mixes up old and new messages.
    private long _lastId = (DateTimeOffset.UtcNow - new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)).Ticks / TimeSpan.TicksPerMillisecond;

    public void Publish(PushMessage m)
    {
        lock (_gate)
        {
            var msg = new AppMessage(++_lastId, m.Title, m.Body, m.Priority, m.ClickUrl, m.Tags, clock.GetUtcNow());
            if (!_recent.TryGetValue(m.Topic, out var list)) _recent[m.Topic] = list = new LinkedList<AppMessage>();
            list.AddLast(msg);
            while (list.Count > Keep) list.RemoveFirst();
            if (_subscribers.TryGetValue(m.Topic, out var subs))
                foreach (var s in subs) s.Writer.TryWrite(msg);
        }
    }

    /// <summary>Messages after <paramref name="afterId"/> (max. one day old) and a live feed until the subscription is disposed.</summary>
    public Subscription Subscribe(string topic, long? afterId)
    {
        var channel = Channel.CreateBounded<AppMessage>(new BoundedChannelOptions(200) { FullMode = BoundedChannelFullMode.DropOldest });
        lock (_gate)
        {
            var missed = afterId is { } after && _recent.TryGetValue(topic, out var list)
                ? list.Where(m => m.Id > after && clock.GetUtcNow() - m.TimeUtc < TimeSpan.FromDays(1)).ToList()
                : [];
            if (!_subscribers.TryGetValue(topic, out var subs)) _subscribers[topic] = subs = [];
            subs.Add(channel);
            return new Subscription(missed, channel.Reader, () =>
            {
                lock (_gate)
                {
                    subs.Remove(channel);
                    if (subs.Count == 0) _subscribers.Remove(topic);
                }
            });
        }
    }

    /// <summary>Number of parent apps connected right now for a family topic.</summary>
    public int Connected(string topic)
    {
        lock (_gate) return _subscribers.TryGetValue(topic, out var subs) ? subs.Count : 0;
    }

    public sealed class Subscription(IReadOnlyList<AppMessage> missed, ChannelReader<AppMessage> live, Action dispose) : IDisposable
    {
        public IReadOnlyList<AppMessage> Missed { get; } = missed;

        public ChannelReader<AppMessage> Live { get; } = live;

        public void Dispose() => dispose();
    }
}
