using System.Drawing.Imaging;

namespace PaCo.Client.Agent;

/// <summary>Captures all monitors of the child's session as a compressed JPEG.</summary>
internal static class ScreenCapture
{
    // Small enough for a weak laptop on a poor connection: ≈ 60–150 KB. Readable for parents, not a full-resolution copy.
    private const int MaxWidth = 1280;
    private const int TargetBytes = 150_000;

    public static byte[] CaptureJpeg(long quality = 55)
    {
        var bounds = SystemInformation.VirtualScreen;
        using var full = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(full))
            g.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);

        var jpeg = Encode(full, Math.Min(MaxWidth, bounds.Width), quality);
        // Busy screens (photos, videos) compress badly: one more, smaller try instead of a slow upload.
        if (jpeg.Length > TargetBytes) jpeg = Encode(full, Math.Min(960, bounds.Width), 45);
        return jpeg;
    }

    private static byte[] Encode(Bitmap full, int width, long quality)
    {
        var height = Math.Max(1, (int)((long)full.Height * width / Math.Max(1, full.Width)));
        using var scaled = new Bitmap(Math.Max(1, width), height, PixelFormat.Format24bppRgb);
        using (var g = Graphics.FromImage(scaled))
        {
            // Plain bilinear: much cheaper than the high-quality filter on old CPUs, still readable.
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
            g.DrawImage(full, 0, 0, scaled.Width, scaled.Height);
        }
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using var p = new EncoderParameters(1);
        p.Param[0] = new EncoderParameter(Encoder.Quality, quality);
        using var ms = new MemoryStream();
        scaled.Save(ms, codec, p);
        return ms.ToArray();
    }
}
