using Android.Content;
using Android.Media;
using PaCo.Shared;
using AudioStream = Android.Media.Stream;
using Encoding = Android.Media.Encoding;

namespace PaCo.Android;

/// <summary>
/// The lock alarm on the phone: plays on the alarm channel (like an alarm clock, so "silent" mode does not mute it) at
/// full volume, in a loop. Turning the volume down does not help – every tick puts it back up.
/// </summary>
internal static class AlarmPlayer
{
    private static AudioTrack? _track;

    /// <summary>The alarm volume before the alarm, kept on disk so it comes back even if the app was restarted (update,
    /// crash) while the alarm played.</summary>
    private const string Prefs = "alarm", VolumeKey = "volumeBefore";

    public static bool Playing => _track is not null;

    private static readonly object Gate = new();

    public static void Set(Context ctx, bool on)
    {
        lock (Gate) SetLocked(ctx, on);
    }

    private static void SetLocked(Context ctx, bool on)
    {
        var am = (AudioManager?)ctx.GetSystemService(Context.AudioService);
        if (am is null) return;
        if (!on)
        {
            Stop(ctx, am);
            return;
        }
        try
        {
            var max = am.GetStreamMaxVolume(AudioStream.Alarm);
            if (_track is null)
            {
                var prefs = ctx.GetSharedPreferences(Prefs, FileCreationMode.Private)!;
                if (!prefs.Contains(VolumeKey)) prefs.Edit()!.PutInt(VolumeKey, am.GetStreamVolume(AudioStream.Alarm))!.Commit();
                var samples = AlarmSound.Samples();
                var track = new AudioTrack.Builder()
                    .SetAudioAttributes(new AudioAttributes.Builder()!.SetUsage(AudioUsageKind.Alarm)!.SetContentType(AudioContentType.Sonification)!.Build()!)
                    .SetAudioFormat(new AudioFormat.Builder()!.SetEncoding(Encoding.Pcm16bit)!.SetSampleRate(AlarmSound.SampleRate)!.SetChannelMask(ChannelOut.Mono)!.Build()!)
                    .SetTransferMode(AudioTrackMode.Static)
                    .SetBufferSizeInBytes(samples.Length * 2)
                    .Build();
                track.Write(samples, 0, samples.Length);
                track.SetLoopPoints(0, samples.Length, -1);
                track.Play();
                _track = track;
                Log.Info("Alarm gestartet");
            }
            if (am.GetStreamVolume(AudioStream.Alarm) < max) am.SetStreamVolume(AudioStream.Alarm, max, 0);
        }
        catch (Exception ex)
        {
            Log.Error("Alarm abspielen", ex);
            Stop(ctx, am);
        }
    }

    private static void Stop(Context ctx, AudioManager am)
    {
        if (_track is { } track)
        {
            _track = null;
            try
            {
                track.Stop();
                track.Release();
            }
            catch (Exception ex) { Log.Warn($"Alarm beenden: {ex.Message}"); }
            Log.Info("Alarm beendet");
        }
        var prefs = ctx.GetSharedPreferences(Prefs, FileCreationMode.Private);
        if (prefs is null || !prefs.Contains(VolumeKey)) return;
        try { am.SetStreamVolume(AudioStream.Alarm, prefs.GetInt(VolumeKey, 0), 0); }
        catch (Exception ex) { Log.Warn($"Alarm-Lautstärke zurück: {ex.Message}"); }
        prefs.Edit()!.Remove(VolumeKey)!.Commit();
    }
}
