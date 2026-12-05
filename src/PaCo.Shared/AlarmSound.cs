using System.Buffers.Binary;

namespace PaCo.Shared;

/// <summary>
/// The lock alarm: a rising siren with a dissonant second voice and a fast tremolo – unpleasant on purpose, so it is
/// quicker to do the task (or put the device away) than to listen to it. Generated, so no sound file is needed.
/// </summary>
public static class AlarmSound
{
    public const int SampleRate = 22050;

    /// <summary>One loop (2 seconds) as 16-bit mono PCM samples.</summary>
    public static short[] Samples()
    {
        var n = SampleRate * 2;
        var samples = new short[n];
        double phase1 = 0, phase2 = 0;
        for (var i = 0; i < n; i++)
        {
            var t = (double)i / SampleRate;
            // Four sweeps of half a second from 600 to 1500 Hz, and a tritone above it.
            var sweep = t % 0.5 / 0.5;
            var f1 = 600 + 900 * sweep;
            var f2 = f1 * 1.414;
            phase1 += 2 * Math.PI * f1 / SampleRate;
            phase2 += 2 * Math.PI * f2 / SampleRate;
            // Square-ish main voice (harsh), sine second voice, 9 Hz tremolo.
            var v = 0.55 * Math.Tanh(4 * Math.Sin(phase1)) + 0.3 * Math.Sin(phase2);
            v *= 0.75 + 0.25 * Math.Sin(2 * Math.PI * 9 * t);
            // Short fade at the loop ends against clicks.
            var edge = Math.Min(1, Math.Min(i, n - 1 - i) / (SampleRate * 0.005));
            samples[i] = (short)Math.Clamp(v * edge * 30000, short.MinValue, short.MaxValue);
        }
        return samples;
    }

    /// <summary>The loop as a WAV file (for players that take files or streams).</summary>
    public static byte[] Wav()
    {
        var pcm = Samples();
        var data = pcm.Length * 2;
        var wav = new byte[44 + data];
        var s = wav.AsSpan();
        "RIFF"u8.CopyTo(s);
        BinaryPrimitives.WriteInt32LittleEndian(s[4..], 36 + data);
        "WAVEfmt "u8.CopyTo(s[8..]);
        BinaryPrimitives.WriteInt32LittleEndian(s[16..], 16);
        BinaryPrimitives.WriteInt16LittleEndian(s[20..], 1); // PCM
        BinaryPrimitives.WriteInt16LittleEndian(s[22..], 1); // mono
        BinaryPrimitives.WriteInt32LittleEndian(s[24..], SampleRate);
        BinaryPrimitives.WriteInt32LittleEndian(s[28..], SampleRate * 2);
        BinaryPrimitives.WriteInt16LittleEndian(s[32..], 2);
        BinaryPrimitives.WriteInt16LittleEndian(s[34..], 16);
        "data"u8.CopyTo(s[36..]);
        BinaryPrimitives.WriteInt32LittleEndian(s[40..], data);
        for (var i = 0; i < pcm.Length; i++) BinaryPrimitives.WriteInt16LittleEndian(s[(44 + i * 2)..], pcm[i]);
        return wav;
    }

    /// <summary>Seconds after the lock before the alarm starts – time to put the device away.</summary>
    public const int GraceSeconds = 30;

    /// <summary>The parents want the alarm for this block.</summary>
    public static bool Wanted(ChildPolicy child, Evaluation eval) =>
        !eval.Allowed && !child.Paused && (eval.Reason == BlockReason.TaskOpen ? child.Task?.Alarm == true : child.LockAlarm);
}
