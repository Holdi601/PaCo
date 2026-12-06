using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace PaCo.Shared;

/// <summary>
/// Task and topic codes – the same 10 digits as time codes (<see cref="UnlockCodes"/>), the same child key, but their own
/// MAC domain, so no code can be passed off as another kind.
///   Task code:  "NNNNN-CCCCC"  NNNNN = random, MAC over child | task id | NNNNN – valid until the task is done (any day).
///   Topic code: "TMMNN-CCCCC"  T = topic number (1–9), MM = minutes / 5 (00 = rest of the day), NN = nonce per topic and
///                              day, MAC over child | day | T | MM | NN – valid today, once.
/// </summary>
public static class SpecialCodes
{
    public const int MaxTopicNonce = 99;

    public static string GenerateTask(ReadOnlySpan<byte> key, Guid childId, Guid taskId, int nonce)
    {
        if (nonce is < 0 or > 99_999) throw new ArgumentOutOfRangeException(nameof(nonce));
        return string.Create(CultureInfo.InvariantCulture, $"{nonce:00000}-{TaskMac(key, childId, taskId, nonce):00000}");
    }

    public static string GenerateTopic(ReadOnlySpan<byte> key, Guid childId, DateOnly day, WebTopic topic, int minutes, int nonce)
    {
        if (minutes < 0 || minutes > UnlockCodes.MaxMinutes || minutes % 5 != 0) throw new ArgumentOutOfRangeException(nameof(minutes));
        if (nonce is < 0 or > MaxTopicNonce) throw new ArgumentOutOfRangeException(nameof(nonce));
        var mm = minutes / 5;
        return string.Create(CultureInfo.InvariantCulture, $"{topic.Number}{mm:00}{nonce:00}-{TopicMac(key, childId, day, topic.Number, mm, nonce):00000}");
    }

    /// <summary>Task code for the open task (does not check whether it was already used).</summary>
    public static bool IsTaskCode(ReadOnlySpan<byte> key, Guid childId, Guid taskId, string input)
    {
        if (!Digits(input, out var d)) return false;
        var nonce = int.Parse(d.AsSpan(0, 5), CultureInfo.InvariantCulture);
        return Same(TaskMac(key, childId, taskId, nonce), int.Parse(d.AsSpan(5), CultureInfo.InvariantCulture));
    }

    public readonly record struct TopicCode(WebTopic Topic, int Minutes, int Nonce);

    public static bool TryTopicCode(ReadOnlySpan<byte> key, Guid childId, DateOnly day, string input, out TopicCode code)
    {
        code = default;
        if (!Digits(input, out var d)) return false;
        var number = d[0] - '0';
        var mm = int.Parse(d.AsSpan(1, 2), CultureInfo.InvariantCulture);
        var nonce = int.Parse(d.AsSpan(3, 2), CultureInfo.InvariantCulture);
        if (WebTopics.ByNumber(number) is not { } topic || mm * 5 > UnlockCodes.MaxMinutes) return false;
        if (!Same(TopicMac(key, childId, day, number, mm, nonce), int.Parse(d.AsSpan(5), CultureInfo.InvariantCulture))) return false;
        code = new TopicCode(topic, mm * 5, nonce);
        return true;
    }

    private static bool Digits(string input, out string digits)
    {
        var sb = new StringBuilder(10);
        foreach (var ch in input)
        {
            if (ch is ' ' or '-') continue;
            if (ch is < '0' or > '9' || sb.Length == 10) { digits = ""; return false; }
            sb.Append(ch);
        }
        digits = sb.ToString();
        return digits.Length == 10;
    }

    private static bool Same(int expected, int given)
    {
        Span<byte> a = stackalloc byte[4], b = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(a, expected);
        BinaryPrimitives.WriteInt32BigEndian(b, given);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }

    private static int TaskMac(ReadOnlySpan<byte> key, Guid childId, Guid taskId, int nonce) =>
        Mac(key, string.Create(CultureInfo.InvariantCulture, $"paco-task-v1|{childId:N}|{taskId:N}|{nonce:00000}"));

    private static int TopicMac(ReadOnlySpan<byte> key, Guid childId, DateOnly day, int number, int mm, int nonce) =>
        Mac(key, string.Create(CultureInfo.InvariantCulture, $"paco-topic-v1|{childId:N}|{FamilyClock.DayKey(day)}|{number}|{mm:00}|{nonce:00}"));

    private static int Mac(ReadOnlySpan<byte> key, string message)
    {
        Span<byte> hash = stackalloc byte[32];
        HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(message), hash);
        return (int)(BinaryPrimitives.ReadUInt32BigEndian(hash) % 100_000);
    }
}

/// <summary>What a code typed on the device did (the devices turn this into their own texts and events).</summary>
public enum RedeemOutcome
{
    Wrong,
    AlreadyUsed,
    /// <summary>A valid topic code for a topic this person may not open with a code (adult content for minors).</summary>
    NotAllowed,
    Time,
    Task,
    Topic,
}

public readonly record struct Redeemed(RedeemOutcome Outcome, int Minutes = 0, WebTopic? Topic = null, string? TaskTitle = null);

/// <summary>One place for all code kinds, used by the PC and the phone (throttling and texts stay with them).</summary>
public static class CodeRedeemer
{
    public static Redeemed Redeem(ReadOnlySpan<byte> key, ChildPolicy child, DayUsage usage, DateOnly day, DateTimeOffset now, string input)
    {
        if (UnlockCodes.TryValidate(key, child.ChildId, day, input, out var time))
        {
            if (usage.Codes.Any(c => c.Nonce == time.Nonce)) return new(RedeemOutcome.AlreadyUsed);
            usage.Codes.Add(new RedeemedCode { Nonce = time.Nonce, Minutes = time.Minutes, RedeemedUtc = now });
            return new(RedeemOutcome.Time, time.Minutes);
        }
        if (child.Task is { } task && SpecialCodes.IsTaskCode(key, child.ChildId, task.Id, input))
        {
            if (usage.TasksDone.Contains(task.Id)) return new(RedeemOutcome.AlreadyUsed);
            usage.TasksDone.Add(task.Id);
            return new(RedeemOutcome.Task, TaskTitle: task.Title);
        }
        if (SpecialCodes.TryTopicCode(key, child.ChildId, day, input, out var topic))
        {
            if (!WebTopics.CodeAllowed(child, topic.Topic)) return new(RedeemOutcome.NotAllowed, Topic: topic.Topic);
            if (usage.TopicUnlocks.Any(u => u.Topic == topic.Topic.Id && u.Nonce == topic.Nonce)) return new(RedeemOutcome.AlreadyUsed);
            usage.TopicUnlocks.Add(new TopicUnlock
            {
                Topic = topic.Topic.Id, Nonce = topic.Nonce, RedeemedUtc = now,
                UntilUtc = topic.Minutes == 0 ? null : now.AddMinutes(topic.Minutes),
            });
            return new(RedeemOutcome.Topic, topic.Minutes, topic.Topic);
        }
        return new(RedeemOutcome.Wrong);
    }
}
