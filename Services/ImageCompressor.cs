using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TodoApp.Services;

/// <summary>
/// 把图片压缩成适合嵌入 Markdown 的 data URI。
/// 优先保留原图（体积和尺寸都合适时），否则按长边和体积迭代压缩。
/// </summary>
public static class ImageCompressor
{
    private const int DefaultMaxSide = 1600;
    private const long DefaultTargetBytes = 320 * 1024;

    public sealed record CompressedImage(string DataUri, int ByteCount, string MimeType);

    public static CompressedImage? Compress(string path, int maxSide = DefaultMaxSide,
        long targetBytes = DefaultTargetBytes)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path)) return null;

        try
        {
            using var stream = File.OpenRead(path);
            var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);
            if (decoder.Frames.Count == 0) return null;

            var frame = decoder.Frames[0];
            if (frame.PixelWidth <= 0 || frame.PixelHeight <= 0) return null;

            var extension = Path.GetExtension(path).ToLowerInvariant();
            var originalBytes = File.ReadAllBytes(path);
            var originalMime = MimeForExtension(extension);

            // 本来就是小图时直接嵌入原文件，避免二次压缩损失画质。
            if (originalMime != null &&
                originalBytes.Length <= targetBytes &&
                Math.Max(frame.PixelWidth, frame.PixelHeight) <= maxSide)
            {
                return Build(originalBytes, originalMime);
            }

            var candidates = new (int MaxSide, int Quality)[]
            {
                (maxSide, 82), (1400, 78), (1200, 74), (1000, 70), (800, 66), (640, 60)
            };

            CompressedImage? best = null;
            var tryPng = extension is ".png" or ".gif" or ".bmp" or ".tif" or ".tiff";

            foreach (var (side, quality) in candidates)
            {
                var white = Render(frame, side, whiteBackground: true);
                if (white == null) continue;

                var choices = new List<CompressedImage>();

                if (tryPng)
                {
                    var transparent = Render(frame, side, whiteBackground: false);
                    if (transparent != null)
                    {
                        var png = Encode(transparent, "image/png", 0);
                        if (png != null) choices.Add(png);
                    }
                }

                var jpeg = Encode(white, "image/jpeg", quality);
                if (jpeg != null) choices.Add(jpeg);

                var choice = choices.OrderBy(c => c.ByteCount).FirstOrDefault();
                if (choice == null) continue;

                if (best == null || choice.ByteCount < best.ByteCount) best = choice;
                if (choice.ByteCount <= targetBytes) return choice;
            }

            return best;
        }
        catch
        {
            return null;
        }
    }

    private static BitmapSource? Render(BitmapSource source, int maxSide, bool whiteBackground)
    {
        try
        {
            var width = source.PixelWidth;
            var height = source.PixelHeight;
            var scale = Math.Min(1.0, (double)maxSide / Math.Max(width, height));
            var targetWidth = Math.Max(1, (int)Math.Round(width * scale));
            var targetHeight = Math.Max(1, (int)Math.Round(height * scale));

            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                if (whiteBackground)
                    dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, targetWidth, targetHeight));

                BitmapSource drawSource = source;
                if (scale < 0.999)
                    drawSource = new TransformedBitmap(source, new ScaleTransform(scale, scale));

                dc.DrawImage(drawSource, new Rect(0, 0, targetWidth, targetHeight));
            }

            var bitmap = new RenderTargetBitmap(targetWidth, targetHeight, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);
            bitmap.Freeze();
            return bitmap;
        }
        catch
        {
            return null;
        }
    }

    private static CompressedImage? Encode(BitmapSource source, string mime, int quality)
    {
        try
        {
            BitmapEncoder encoder = mime == "image/png"
                ? new PngBitmapEncoder()
                : new JpegBitmapEncoder { QualityLevel = quality };

            encoder.Frames.Add(BitmapFrame.Create(source));
            using var stream = new MemoryStream();
            encoder.Save(stream);
            var bytes = stream.ToArray();
            return bytes.Length == 0 ? null : Build(bytes, mime);
        }
        catch
        {
            return null;
        }
    }

    private static CompressedImage Build(byte[] bytes, string mime)
        => new($"data:{mime};base64,{Convert.ToBase64String(bytes)}", bytes.Length, mime);

    private static string? MimeForExtension(string extension) => extension switch
    {
        ".jpg" or ".jpeg" => "image/jpeg",
        ".png" => "image/png",
        ".gif" => "image/gif",
        ".bmp" => "image/bmp",
        _ => null
    };
}
