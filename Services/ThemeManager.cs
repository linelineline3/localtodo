using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace TodoApp.Services;

/// <summary>
/// 负责主题解析、配色表生成、壁纸读取与系统主题监听。
/// 所有界面颜色都通过动态资源与 <see cref="BrushFor"/> 从当前主题实时取色。
/// </summary>
public static class ThemeManager
{
    public const string LightCode = "light";
    public const string DarkCode = "dark";
    public const string SystemCode = "system";
    public const string ChinaRedCode = "chinaRed";
    public const string ImageCode = "image";

    private enum ThemeKind { Light, Dark, ChinaRed, Image }

    /// <summary>归一化的壁纸裁切区域（0..1 相对原图坐标），用于只保留用户选中的显示范围。</summary>
    public readonly record struct WallpaperCrop(double X, double Y, double Width, double Height);

    private readonly record struct Hsl(double H, double S, double L);

    private static readonly HashSet<string> ExcludedPriorityBlue = new(StringComparer.OrdinalIgnoreCase)
    {
        "3B82F6", "2563EB", "E3EEFF", "F1F6FF", "D6E5FF", "EBF2FE"
    };

    private static readonly Dictionary<string, string> DarkSurfaceMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["F4F6FB"] = "11151F",
        ["FFFFFF"] = "1B2230",
        ["FCFDFF"] = "1D2534",
        ["FBFCFE"] = "1C2432",
        ["F8FAFE"] = "171E2B",
        ["F8FAFD"] = "171E2B",
        ["F7F9FD"] = "141A26",
        ["F6F8FD"] = "1E2635",
        ["F6F8FC"] = "1E2635",
        ["F5F7FC"] = "1E2635",
        ["F5F7FB"] = "1E2635",
        ["F3F6FB"] = "242C3C",
        ["F3F5FA"] = "242C3C",
        ["F2F5FA"] = "242C3C",
        ["F2F5FB"] = "242C3C",
        ["F1F4FB"] = "232B3B",
        ["F1F4FA"] = "232B3B",
        ["F1F3F8"] = "232B3B",
        ["F5F8FF"] = "232C4A",
        ["F4F7FE"] = "222B48",
        ["EEF2FF"] = "222B48",
        ["EBF2FE"] = "1E3046",
        ["E5EAF5"] = "2A3346",
        ["E5ECF8"] = "252E40",
        ["E8EDF5"] = "2A3340",
        ["E9EEF9"] = "263042",
        ["EDF1F8"] = "252D3C",
        ["EDF1F9"] = "252D3C",
        ["EDF1F7"] = "252D3C",
        ["EEF1F7"] = "252D3C",
        ["EEF2F8"] = "252D3C",
        ["EEF2F9"] = "252D3C",
        ["EEF3FB"] = "252D3C",
        ["EFF2F9"] = "252D3C",
        ["DCE2ED"] = "3E485B"
    };

    private static readonly Dictionary<string, double> ImageSurfaceAlpha = new(StringComparer.OrdinalIgnoreCase)
    {
        ["F4F6FB"] = 0.22,
        ["F7F9FD"] = 0.38,
        ["F8FAFD"] = 0.48,
        ["F8FAFE"] = 0.48,
        ["FBFCFE"] = 0.58,
        ["FCFDFF"] = 0.58,
        ["FFFFFF"] = 0.66,
        ["E5EAF5"] = 0.36,
        ["E5ECF8"] = 0.38,
        ["E6EAF2"] = 0.36,
        ["E8EDF5"] = 0.40,
        ["E9EEF9"] = 0.40,
        ["EDF1F8"] = 0.40,
        ["EDF1F9"] = 0.40,
        ["EDF1F7"] = 0.40,
        ["EEF1F7"] = 0.40,
        ["EEF2F8"] = 0.40,
        ["EEF2F9"] = 0.40,
        ["EEF3FB"] = 0.40,
        ["EFF2F9"] = 0.40,
        ["F3F6FB"] = 0.40,
        ["F3F5FA"] = 0.40,
        ["F5F7FB"] = 0.42,
        ["F5F7FC"] = 0.42,
        ["F6F8FC"] = 0.42,
        ["F6F8FD"] = 0.42,
        ["F1F4FA"] = 0.42,
        ["F1F4FB"] = 0.42,
        ["F1F3F8"] = 0.42,
        ["F2F5FA"] = 0.42,
        ["F2F5FB"] = 0.42,
        ["F4F7FC"] = 0.44,
        ["F4F7FE"] = 0.46,
        ["F5F8FF"] = 0.46,
        ["DCE2ED"] = 0.44,
        ["B4BFD4"] = 0.56
    };

    private static readonly Dictionary<string, string> RedSurfaceMap = new(StringComparer.OrdinalIgnoreCase)
    {
        ["FFFFFF"] = "FFFDFC",
        ["FCFDFF"] = "FFFBFB",
        ["FBFCFE"] = "FFF9F8"
    };

    private static readonly Dictionary<string, SolidColorBrush> BrushCache = new(StringComparer.OrdinalIgnoreCase);

    private static ThemeKind _kind = ThemeKind.Light;
    private static bool _wallpaperDark;
    private static string _signature = "";
    private static bool _initialized;
    private static string _imageFile = "";
    private static BitmapSource? _wallpaperImage;

    private static Color _accentMain = Color.FromRgb(0x5B, 0x7C, 0xFA);
    private static Color _accentSecondary = Color.FromRgb(0x8A, 0x5C, 0xF6);
    private static Color _accentSoftA = Color.FromRgb(0xED, 0xF1, 0xFF);
    private static Color _accentSoftB = Color.FromRgb(0xF4, 0xED, 0xFF);
    private static double _accentHue = 228;

    public static string SettingCode { get; private set; } = SystemCode;
    public static bool IsImageTheme => _kind == ThemeKind.Image && _wallpaperImage != null;
    public static string? WallpaperPath { get; private set; }
    public static BitmapSource? WallpaperImage => _wallpaperImage;
    public static string? ThemeImageFile => _imageFile;
    public static bool IsDarkBase => _kind == ThemeKind.Dark || (_kind == ThemeKind.Image && _wallpaperDark);

    /// <summary>主题解析结果发生变化（需要刷新界面与壁纸层）时触发。</summary>
    public static event EventHandler? ThemeChanged;

    public static string NormalizeSetting(string? value)
    {
        var v = (value ?? "").Trim();
        if (v.Equals(DarkCode, StringComparison.OrdinalIgnoreCase)) return DarkCode;
        if (v.Equals(SystemCode, StringComparison.OrdinalIgnoreCase)) return SystemCode;
        if (v.Equals(ChinaRedCode, StringComparison.OrdinalIgnoreCase) ||
            v.Equals("red", StringComparison.OrdinalIgnoreCase) ||
            v.Equals("chinesered", StringComparison.OrdinalIgnoreCase)) return ChinaRedCode;
        if (v.Equals(ImageCode, StringComparison.OrdinalIgnoreCase)) return ImageCode;
        if (v.Equals(LightCode, StringComparison.OrdinalIgnoreCase)) return LightCode;
        return SystemCode;
    }

    public static void Initialize(string setting, string? imageFile)
    {
        SettingCode = NormalizeSetting(setting);
        _imageFile = imageFile ?? "";
        ResolvePalette();
        ApplyResources();
        _initialized = true;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    /// <summary>
    /// 应用新的主题设置。返回是否产生了视觉变化（用于决定是否触发 ThemeChanged）。
    /// </summary>
    public static bool ApplySetting(string setting, string? imageFile = null)
    {
        var normalized = NormalizeSetting(setting);
        var nextImage = imageFile ?? _imageFile;
        SettingCode = normalized;
        _imageFile = nextImage ?? "";
        bool changed = ResolvePalette();
        if (!_initialized)
        {
            ApplyResources();
            _initialized = true;
            changed = true;
        }
        else if (changed)
        {
            ApplyResources();
        }

        if (changed)
        {
            ThemeChanged?.Invoke(null, EventArgs.Empty);
        }

        return changed;
    }

    private static void OnUserPreferenceChanged(object? sender, UserPreferenceChangedEventArgs e)
    {
        if (SettingCode != SystemCode) return;
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null)
            dispatcher.BeginInvoke(() => ApplySetting(SystemCode));
        else
            ApplySetting(SystemCode);
    }

    private static bool ResolvePalette()
    {
        var targetKind = ThemeKind.Light;
        string? wallpaperPath = null;
        bool wallpaperDark = false;
        BitmapSource? wallpaper = null;
        Color accentMain;
        Color accentSecond;
        Color softA;
        Color softB;
        double accentHue = 228;

        switch (SettingCode)
        {
            case DarkCode:
                targetKind = ThemeKind.Dark;
                accentMain = Color.FromRgb(0x6C, 0x84, 0xFF);
                accentSecond = Color.FromRgb(0x9B, 0x8C, 0xFF);
                softA = Color.FromRgb(0x23, 0x2D, 0x4D);
                softB = Color.FromRgb(0x2E, 0x27, 0x50);
                accentHue = 228;
                break;
            case SystemCode:
                if (IsWindowsLightTheme())
                {
                    targetKind = ThemeKind.Light;
                    accentMain = Color.FromRgb(0x5B, 0x7C, 0xFA);
                    accentSecond = Color.FromRgb(0x8A, 0x5C, 0xF6);
                    softA = Color.FromRgb(0xED, 0xF1, 0xFF);
                    softB = Color.FromRgb(0xF4, 0xED, 0xFF);
                }
                else
                {
                    targetKind = ThemeKind.Dark;
                    accentMain = Color.FromRgb(0x6C, 0x84, 0xFF);
                    accentSecond = Color.FromRgb(0x9B, 0x8C, 0xFF);
                    softA = Color.FromRgb(0x23, 0x2D, 0x4D);
                    softB = Color.FromRgb(0x2E, 0x27, 0x50);
                }
                break;
            case ChinaRedCode:
                targetKind = ThemeKind.ChinaRed;
                accentMain = Color.FromRgb(0xC8, 0x10, 0x2E);
                accentSecond = Color.FromRgb(0xE0, 0x35, 0x3C);
                softA = Color.FromRgb(0xFD, 0xE9, 0xEA);
                softB = Color.FromRgb(0xFC, 0xDD, 0xDD);
                accentHue = 355;
                break;
            case ImageCode:
                targetKind = ThemeKind.Image;
                var path = GetWallpaperFullPath(_imageFile);
                if (path != null)
                {
                    wallpaper = LoadBitmap(path, 2560);
                    if (wallpaper != null)
                    {
                        wallpaperPath = path;
                        var analysis = AnalyzeWallpaper(path);
                        wallpaperDark = analysis.IsDark;
                        accentHue = analysis.Hue;
                        accentMain = ToAccentColor(analysis.Hue, Math.Max(0.62, analysis.Saturation), wallpaperDark);
                        accentSecond = ToAccentColor((analysis.Hue + 18 + 360) % 360,
                            Math.Max(0.56, analysis.Saturation * 0.92), wallpaperDark);
                        var baseTint = wallpaperDark ? Color.FromRgb(13, 18, 28) : Colors.White;
                        softA = Blend(baseTint, accentMain, wallpaperDark ? 0.30 : 0.14);
                        softB = Blend(baseTint, accentSecond, wallpaperDark ? 0.28 : 0.12);
                    }
                    else
                    {
                        targetKind = ThemeKind.Light;
                        accentMain = Color.FromRgb(0x5B, 0x7C, 0xFA);
                        accentSecond = Color.FromRgb(0x8A, 0x5C, 0xF6);
                        softA = Color.FromRgb(0xED, 0xF1, 0xFF);
                        softB = Color.FromRgb(0xF4, 0xED, 0xFF);
                    }
                }
                else
                {
                    targetKind = ThemeKind.Light;
                    accentMain = Color.FromRgb(0x5B, 0x7C, 0xFA);
                    accentSecond = Color.FromRgb(0x8A, 0x5C, 0xF6);
                    softA = Color.FromRgb(0xED, 0xF1, 0xFF);
                    softB = Color.FromRgb(0xF4, 0xED, 0xFF);
                }
                break;
            default:
                accentMain = Color.FromRgb(0x5B, 0x7C, 0xFA);
                accentSecond = Color.FromRgb(0x8A, 0x5C, 0xF6);
                softA = Color.FromRgb(0xED, 0xF1, 0xFF);
                softB = Color.FromRgb(0xF4, 0xED, 0xFF);
                break;
        }

        var fileStamp = "";
        if (wallpaperPath != null)
        {
            try
            {
                var bytes = File.ReadAllBytes(wallpaperPath);
                fileStamp = Convert.ToHexString(SHA256.HashData(bytes));
            }
            catch
            {
                try
                {
                    var info = new FileInfo(wallpaperPath);
                    fileStamp = $"{info.Length}:{info.LastWriteTimeUtc.Ticks}";
                }
                catch
                {
                    fileStamp = wallpaperPath;
                }
            }
        }
        var signature = $"{targetKind}|{wallpaperDark}|{wallpaperPath}|{fileStamp}|{accentMain}|{accentSecond}";
        if (signature == _signature)
        {
            // 设置代码本身可能变化但解析结果一致（如 system 与 light 同为浅色），无需刷新视觉。
            return false;
        }

        _signature = signature;
        _kind = targetKind;
        _wallpaperDark = wallpaperDark;
        WallpaperPath = wallpaperPath;
        _wallpaperImage = wallpaper;
        _accentMain = accentMain;
        _accentSecondary = accentSecond;
        _accentSoftA = softA;
        _accentSoftB = softB;
        _accentHue = accentHue;
        BrushCache.Clear();
        return true;
    }

    public static bool WallpaperFileExists(string? fileName) => GetWallpaperFullPath(fileName) != null;

    /// <summary>验证、按选区裁剪并保存用户选择的壁纸到配置目录的 theme 文件夹。</summary>
    public static bool TryImportWallpaper(string sourcePath, WallpaperCrop? crop, out string? fileName)
    {
        fileName = null;
        string? temp = null;
        try
        {
            if (string.IsNullOrWhiteSpace(sourcePath) || !File.Exists(sourcePath)) return false;

            var bitmap = LoadBitmapForImport(sourcePath);
            if (bitmap == null) return false;

            if (crop is { } c)
            {
                var srcW = bitmap.PixelWidth;
                var srcH = bitmap.PixelHeight;
                var x = Math.Clamp((int)Math.Round(c.X * srcW), 0, srcW - 1);
                var y = Math.Clamp((int)Math.Round(c.Y * srcH), 0, srcH - 1);
                var w = Math.Clamp((int)Math.Round(c.Width * srcW), 1, srcW - x);
                var h = Math.Clamp((int)Math.Round(c.Height * srcH), 1, srcH - y);

                BitmapSource cropSource = bitmap;
                if (cropSource.Format != PixelFormats.Bgr32 &&
                    cropSource.Format != PixelFormats.Bgra32 &&
                    cropSource.Format != PixelFormats.Pbgra32)
                {
                    var converted = new FormatConvertedBitmap(cropSource, PixelFormats.Bgra32, null, 0);
                    converted.Freeze();
                    cropSource = converted;
                }

                var cropped = new CroppedBitmap(cropSource, new Int32Rect(x, y, w, h));
                cropped.Freeze();
                bitmap = cropped;
            }

            var dir = AppSettings.ThemeDirectory;
            Directory.CreateDirectory(dir);
            var srcExt = Path.GetExtension(sourcePath).ToLowerInvariant();
            var usePng = srcExt is ".png" or ".bmp" or ".gif" or ".tif" or ".tiff" or "";
            var dest = Path.Combine(dir, usePng ? "theme.png" : "theme.jpg");
            temp = dest + ".tmp";

            BitmapEncoder encoder = usePng
                ? new PngBitmapEncoder()
                : new JpegBitmapEncoder { QualityLevel = 92 };
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var fs = File.Create(temp))
                encoder.Save(fs);
            File.Move(temp, dest, true);
            temp = null;

            // 清掉之前可能使用过的其他扩展名主题图片
            foreach (var old in Directory.GetFiles(dir, "theme.*"))
            {
                if (!string.Equals(Path.GetFullPath(old), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                {
                    try { File.Delete(old); } catch { /* ignore */ }
                }
            }

            fileName = Path.GetFileName(dest);
            return true;
        }
        catch
        {
            if (temp != null)
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { /* ignore */ }
            }
            fileName = null;
            return false;
        }
    }

    /// <summary>导入壁纸时解码原图（过大时限制宽度），供裁剪与保存使用。</summary>
    private static BitmapSource? LoadBitmapForImport(string path)
    {
        const int maxWidth = 3840;
        try
        {
            var bytes = File.ReadAllBytes(path);
            int naturalWidth;
            using (var probeStream = new MemoryStream(bytes, false))
            {
                var decoder = BitmapDecoder.Create(probeStream,
                    BitmapCreateOptions.IgnoreColorProfile, BitmapCacheOption.None);
                if (decoder.Frames.Count == 0) return null;
                naturalWidth = decoder.Frames[0].PixelWidth;
            }

            using var stream = new MemoryStream(bytes, false);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bmp.StreamSource = stream;
            if (naturalWidth > maxWidth) bmp.DecodePixelWidth = maxWidth;
            bmp.EndInit();
            bmp.Freeze();
            return bmp.PixelWidth > 0 && bmp.PixelHeight > 0 ? bmp : null;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetWallpaperFullPath(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return null;
        try
        {
            var name = Path.GetFileName(fileName);
            if (string.IsNullOrEmpty(name)) return null;
            var full = Path.Combine(AppSettings.ThemeDirectory, name);
            return File.Exists(full) ? full : null;
        }
        catch
        {
            return null;
        }
    }

    private static BitmapSource? LoadBitmap(string path, int decodeWidth)
    {
        try
        {
            // 从内存流读取：既避免 WPF 按 URI 缓存导致同路径换图后仍显示旧图，也避免占用文件。
            var bytes = File.ReadAllBytes(path);
            using var stream = new MemoryStream(bytes, false);
            var bmp = new BitmapImage();
            bmp.BeginInit();
            bmp.CacheOption = BitmapCacheOption.OnLoad;
            bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
            bmp.StreamSource = stream;
            if (decodeWidth > 0) bmp.DecodePixelWidth = decodeWidth;
            bmp.EndInit();
            bmp.Freeze();
            return bmp;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsWindowsLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value)
                return value != 0;
        }
        catch
        {
            // 读取失败时退回浅色
        }
        return true;
    }

    private static (bool IsDark, double Hue, double Saturation) AnalyzeWallpaper(string path)
    {
        var small = LoadBitmap(path, 96);
        if (small == null) return (false, 228, 0.75);

        BitmapSource source = small;
        if (small.Format != PixelFormats.Bgra32)
        {
            try
            {
                source = new FormatConvertedBitmap(small, PixelFormats.Bgra32, null, 0);
            }
            catch
            {
                return (false, 228, 0.75);
            }
        }

        int w = source.PixelWidth;
        int h = source.PixelHeight;
        int stride = w * 4;
        var pixels = new byte[stride * h];
        try
        {
            source.CopyPixels(pixels, stride, 0);
        }
        catch
        {
            return (false, 228, 0.75);
        }

        double lumSum = 0;
        long count = 0;
        const int bins = 36;
        var weight = new double[bins];
        var sumR = new double[bins];
        var sumG = new double[bins];
        var sumB = new double[bins];

        for (int y = 0; y < h; y++)
        {
            int row = y * stride;
            for (int x = 0; x < w; x++)
            {
                int i = row + x * 4;
                byte b = pixels[i];
                byte g = pixels[i + 1];
                byte r = pixels[i + 2];
                byte a = pixels[i + 3];
                if (a < 128) continue;

                double rd = r / 255.0, gd = g / 255.0, bd = b / 255.0;
                double lum = 0.2126 * rd + 0.7152 * gd + 0.0722 * bd;
                lumSum += lum;
                count++;

                var hsl = ToHsl(Color.FromRgb(r, g, b));
                if (hsl.S < 0.18 || hsl.L < 0.12 || hsl.L > 0.90) continue;

                double wgt = hsl.S * (1.0 - Math.Abs(hsl.L - 0.5) * 1.1);
                if (wgt < hsl.S * 0.25) wgt = hsl.S * 0.25;
                int bin = ((int)Math.Floor(hsl.H / 10.0)) % bins;
                if (bin < 0) bin += bins;
                weight[bin] += wgt;
                sumR[bin] += r * wgt;
                sumG[bin] += g * wgt;
                sumB[bin] += b * wgt;
            }
        }

        bool isDark = count == 0 || (lumSum / count) < 0.45;
        if (count == 0) return (isDark, 228, 0.75);

        int best = -1;
        for (int i = 0; i < bins; i++)
        {
            if (weight[i] > 0 && (best < 0 || weight[i] > weight[best])) best = i;
        }

        if (best < 0) return (isDark, 228, 0.75);

        double avgR = sumR[best] / weight[best];
        double avgG = sumG[best] / weight[best];
        double avgB = sumB[best] / weight[best];
        var accented = ToHsl(Color.FromRgb(
            (byte)Math.Clamp((int)Math.Round(avgR), 0, 255),
            (byte)Math.Clamp((int)Math.Round(avgG), 0, 255),
            (byte)Math.Clamp((int)Math.Round(avgB), 0, 255)));
        return (isDark, accented.H, Math.Max(0.58, accented.S));
    }

    private static Color ToAccentColor(double hue, double saturation, bool darkBackground)
    {
        double s = Math.Clamp(saturation, 0.58, 0.90);
        double l = darkBackground ? 0.62 : 0.43;
        var color = FromHsl(hue, s, l);

        // 保证作为按钮底色配白色文字时有足够对比度；同时暗色主题下仍保留在深底上的辨识度。
        int guard = 0;
        while (RelativeLuminance(color) > 0.30 && guard++ < 30)
        {
            l -= 0.015;
            color = FromHsl(hue, s, l);
        }
        return color;
    }

    private static double RelativeLuminance(Color c)
    {
        static double Channel(byte v)
        {
            double x = v / 255.0;
            return x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel(c.R) + 0.7152 * Channel(c.G) + 0.0722 * Channel(c.B);
    }

    private static void ApplyResources()
    {
        var app = Application.Current;
        if (app == null) return;
        var res = app.Resources;

        foreach (var key in ThemePalette.XamlKeys)
        {
            res[key] = BuildBrushFromKey(key);
        }

        res["AccentBrush"] = FrozenGradient(_accentMain, _accentSecondary);
        res["AccentSoftBrush"] = FrozenGradient(_accentSoftA, _accentSoftB);
        res["AccentSolid"] = Freeze(new SolidColorBrush(_accentMain));
        res["AccentSoft"] = Freeze(new SolidColorBrush(_accentSoftA));

        Color dialogSurface = _kind switch
        {
            ThemeKind.Dark => Color.FromRgb(0x1B, 0x22, 0x30),
            ThemeKind.ChinaRed => Color.FromRgb(0xFF, 0xFD, 0xFC),
            ThemeKind.Image => _wallpaperDark
                ? WithAlpha(Blend(Color.FromRgb(15, 20, 31), _accentMain, 0.05), 1.0)
                : WithAlpha(Blend(Colors.White, _accentMain, 0.025), 1.0),
            _ => Colors.White
        };
        res["DialogSurfaceBrush"] = Freeze(new SolidColorBrush(dialogSurface));

        Color veil = IsImageTheme
            ? (_wallpaperDark ? Color.FromArgb(0x73, 8, 12, 20) : Color.FromArgb(0x4D, 255, 255, 255))
            : Colors.Transparent;
        res["WallpaperVeilBrush"] = Freeze(new SolidColorBrush(veil));

        // 常用语义画笔，供代码动态取色
        res["ThemeTextPrimary"] = darkOrLightNeutral("#1B2232", "Foreground");
        res["ThemeTextSecondary"] = darkOrLightNeutral("#5A6478", "Foreground");
        res["ThemeTextTertiary"] = darkOrLightNeutral("#8B94A9", "Foreground");
        res["ThemePanel"] = BrushFor("#FFFFFF", "Background");
        res["ThemeSurface"] = BrushFor("#F7F9FD", "Background");
        res["ThemeLine"] = BrushFor("#E6EBF4", "BorderBrush");
    }

    private static SolidColorBrush darkOrLightNeutral(string hex, string role) => BrushFor(hex, role);

    private static LinearGradientBrush FrozenGradient(Color start, Color end)
    {
        var b = new LinearGradientBrush(start, end, new Point(0, 0), new Point(1, 1));
        b.Freeze();
        return b;
    }

    private static SolidColorBrush Freeze(SolidColorBrush brush)
    {
        brush.Freeze();
        return brush;
    }

    private static SolidColorBrush BuildBrushFromKey(string key)
    {
        if (!TryParseKey(key, out var role, out var hex))
            return Freeze(new SolidColorBrush(Colors.Transparent));
        return BrushFor(hex, role);
    }

    private static bool TryParseKey(string key, out string role, out string hex)
    {
        role = "Foreground";
        hex = "000000";
        if (!key.StartsWith("T_", StringComparison.Ordinal)) return false;
        var rest = key.Substring(2);
        int idx = rest.IndexOf('_');
        if (idx <= 0) return false;
        role = rest.Substring(0, idx);
        hex = rest.Substring(idx + 1).ToUpperInvariant();
        return hex.Length is 6 or 8;
    }

    /// <summary>按当前主题把原始色值映射为实际颜色并返回冻结的画刷。</summary>
    public static SolidColorBrush BrushFor(string hex, string role = "Foreground")
    {
        var clean = NormalizeHex(hex);
        var key = $"T_{role}_{clean}";
        if (BrushCache.TryGetValue(key, out var cached)) return cached;
        var color = TransformColor(ParseHex(clean), role, clean);
        var brush = Freeze(new SolidColorBrush(color));
        BrushCache[key] = brush;
        return brush;
    }

    public static Color ColorFor(string hex, string role = "Foreground")
    {
        return TransformColor(ParseHex(NormalizeHex(hex)), role, NormalizeHex(hex));
    }

    private static string NormalizeHex(string hex)
    {
        var s = (hex ?? "").Trim();
        if (s.StartsWith("#", StringComparison.Ordinal)) s = s.Substring(1);
        return s.ToUpperInvariant();
    }

    private static Color ParseHex(string hex)
    {
        if (hex.Length == 6 &&
            byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out var r) &&
            byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out var g) &&
            byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out var b))
            return Color.FromRgb(r, g, b);
        if (hex.Length == 8 &&
            byte.TryParse(hex.AsSpan(0, 2), System.Globalization.NumberStyles.HexNumber, null, out var a) &&
            byte.TryParse(hex.AsSpan(2, 2), System.Globalization.NumberStyles.HexNumber, null, out r) &&
            byte.TryParse(hex.AsSpan(4, 2), System.Globalization.NumberStyles.HexNumber, null, out g) &&
            byte.TryParse(hex.AsSpan(6, 2), System.Globalization.NumberStyles.HexNumber, null, out b))
            return Color.FromArgb(a, r, g, b);
        return Colors.Transparent;
    }

    private static Color TransformColor(Color c, string role, string hex)
    {
        if (c.A < 255) return c;
        role = NormalizeRole(role);
        if (_kind == ThemeKind.Light) return c;

        var hsl = ToHsl(c);
        bool isAccent = IsAccentColor(hex, hsl);
        bool isSemantic = !isAccent && IsSemanticColor(hex, hsl);
        bool isLightSurface = hsl.L > 0.82;
        bool isSurfaceRole = role == "Background" || role == "Fill";

        if (isAccent && !isLightSurface)
        {
            if (role == "BorderBrush")
            {
                if (hex.Equals("5B7CFA", StringComparison.OrdinalIgnoreCase) ||
                    hex.Equals("4C63E6", StringComparison.OrdinalIgnoreCase))
                    return _accentMain;
                return AccentSoftBorder();
            }
            return _accentMain;
        }

        if (isSemantic && !isLightSurface)
        {
            if (_kind == ThemeKind.Dark || (_kind == ThemeKind.Image && _wallpaperDark))
                return BrightenSemantic(c, hsl);
            return c;
        }

        if (isSurfaceRole && isLightSurface)
        {
            return _kind switch
            {
                ThemeKind.Dark => DarkSurface(hsl, hex, isAccent, isSemantic),
                ThemeKind.ChinaRed => RedSurface(hsl, hex, isAccent, isSemantic),
                ThemeKind.Image => ImageSurface(hsl, hex, isAccent, isSemantic),
                _ => c
            };
        }

        if (role == "BorderBrush")
        {
            return _kind switch
            {
                ThemeKind.Dark => DarkBorder(hsl, hex, isAccent, isSemantic),
                ThemeKind.ChinaRed => RedBorder(hsl, hex, isAccent, isSemantic),
                ThemeKind.Image => _wallpaperDark ? DarkBorder(hsl, hex, isAccent, isSemantic) : ImageLightBorder(hsl, hex, isAccent, isSemantic),
                _ => c
            };
        }

        if (role is "Foreground" or "Stroke" or "Brush" or "CaretBrush" or "SelectionBrush")
        {
            return _kind switch
            {
                ThemeKind.Dark => DarkNeutral(c, hsl, role),
                ThemeKind.ChinaRed => RedNeutral(c, hsl, role, isSemantic),
                ThemeKind.Image => _wallpaperDark ? DarkNeutral(c, hsl, role) : ImageLightNeutral(c, hsl, role, isSemantic),
                _ => c
            };
        }

        return c;
    }

    private static string NormalizeRole(string role)
    {
        return role switch
        {
            "CaretBrush" => "CaretBrush",
            "SelectionBrush" => "SelectionBrush",
            "BorderBrush" => "BorderBrush",
            "Background" => "Background",
            "Foreground" => "Foreground",
            "Fill" => "Fill",
            "Stroke" => "Stroke",
            "Brush" => "Brush",
            _ => "Foreground"
        };
    }

    private static bool IsAccentColor(string hex, Hsl hsl)
    {
        if (ExcludedPriorityBlue.Contains(hex)) return false;
        if (hsl.L > 0.82)
            return hsl.H >= 221 && hsl.H <= 236 && hsl.S >= 0.78;
        return hsl.H >= 195 && hsl.H <= 285 && hsl.S >= 0.45;
    }

    private static bool IsSemanticColor(string hex, Hsl hsl)
    {
        if (ExcludedPriorityBlue.Contains(hex)) return true;
        if (hsl.S < 0.35) return false;
        double h = hsl.H;
        if (h >= 335 || h <= 15) return true;
        if (h >= 20 && h <= 50) return true;
        if (h >= 135 && h <= 175) return true;
        return false;
    }

    private static Color AccentSoftBorder()
    {
        if (_kind == ThemeKind.Dark || (_kind == ThemeKind.Image && _wallpaperDark))
            return FromHsl(_accentHue, 0.50, 0.44);
        if (_kind == ThemeKind.ChinaRed)
            return FromHsl(355, 0.62, 0.75);
        if (_kind == ThemeKind.Image)
            return WithAlpha(_accentMain, 0.62);
        return _accentMain;
    }

    private static Color BrightenSemantic(Color c, Hsl hsl)
    {
        double l = Math.Clamp(hsl.L, 0.66, 0.82);
        return FromHsl(hsl.H, Math.Min(0.88, Math.Max(hsl.S, 0.55)), l);
    }

    private static Color DarkSurface(Hsl hsl, string hex, bool isAccent, bool isSemantic)
    {
        if (isSemantic)
        {
            double l = hsl.L > 0.90 ? 0.21 : Math.Clamp(hsl.L, 0.3, 0.7);
            if (hsl.L > 0.90)
                return FromHsl(hsl.H, Math.Min(0.55, Math.Max(0.32, hsl.S * 0.55)), l);
            return BrightenSemantic(ColorFromHsl(hsl), hsl);
        }

        if (isAccent)
        {
            return FromHsl(_accentHue, hsl.S >= 0.9 ? 0.40 : 0.30,
                Math.Clamp(0.20 + (hsl.L - 0.94) * 0.30, 0.20, 0.26));
        }

        if (DarkSurfaceMap.TryGetValue(hex, out var mapped) && mapped.Length == 6)
            return ParseHex(mapped);

        if (hsl.L >= 0.90)
        {
            double t = (hsl.L - 0.82) / 0.18;
            return FromHsl(220, 0.14, Math.Clamp(0.085 + t * 0.095, 0.08, 0.18));
        }
        return FromHsl(220, 0.14, 0.24);
    }

    private static Color RedSurface(Hsl hsl, string hex, bool isAccent, bool isSemantic)
    {
        if (isSemantic) return ColorFromHsl(hsl);
        if (isAccent)
        {
            double l = Math.Clamp(hsl.L - 0.015, 0.90, 0.955);
            return FromHsl(355.5, 0.78, l);
        }
        if (RedSurfaceMap.TryGetValue(hex, out var mapped) && mapped.Length == 6)
            return ParseHex(mapped);
        double outL = Math.Min(0.985, hsl.L + (1.0 - hsl.L) * 0.25 + 0.006);
        return FromHsl(7, 0.42, outL);
    }

    private static Color ImageSurface(Hsl hsl, string hex, bool isAccent, bool isSemantic)
    {
        var baseColor = _wallpaperDark ? Color.FromRgb(13, 18, 28) : Colors.White;
        double alpha = ImageAlphaFor(hex, hsl);

        if (isSemantic)
        {
            Color tint;
            if (_wallpaperDark)
                tint = FromHsl(hsl.H, Math.Min(0.52, Math.Max(0.30, hsl.S * 0.55)), 0.21);
            else
                tint = FromHsl(hsl.H, Math.Min(0.80, Math.Max(0.35, hsl.S * 0.80)), 0.95);
            return WithAlpha(tint, Math.Max(alpha, _wallpaperDark ? 0.58 : 0.62));
        }

        if (isAccent)
        {
            var tint = Blend(baseColor, _accentMain, _wallpaperDark ? 0.30 : 0.13);
            return WithAlpha(tint, Math.Max(alpha, _wallpaperDark ? 0.52 : 0.56));
        }

        return WithAlpha(baseColor, alpha);
    }

    private static double ImageAlphaFor(string hex, Hsl hsl)
    {
        if (ImageSurfaceAlpha.TryGetValue(hex, out var a)) return a;
        if (hsl.L > 0.90)
            return Math.Clamp(0.30 + (hsl.L - 0.80) * 1.6, 0.30, 0.72);
        return 0.45;
    }

    private static Color DarkBorder(Hsl hsl, string hex, bool isAccent, bool isSemantic)
    {
        if (isAccent)
        {
            if (hex.Equals("5B7CFA", StringComparison.OrdinalIgnoreCase))
                return _accentMain;
            return AccentSoftBorder();
        }
        if (isSemantic)
        {
            if (hsl.L > 0.82)
                return FromHsl(hsl.H, Math.Min(0.55, Math.Max(0.35, hsl.S * 0.7)), 0.36);
            return BrightenSemantic(ColorFromHsl(hsl), hsl);
        }
        if (hsl.L <= 0.80)
            return FromHsl(220, 0.16, Math.Clamp(hsl.L + 0.10, 0.26, 0.42));
        return FromHsl(220, 0.18, Math.Clamp(0.22 + (hsl.L - 0.82) * 0.22, 0.22, 0.32));
    }

    private static Color RedBorder(Hsl hsl, string hex, bool isAccent, bool isSemantic)
    {
        if (isAccent)
        {
            if (hex.Equals("5B7CFA", StringComparison.OrdinalIgnoreCase) ||
                hex.Equals("4C63E6", StringComparison.OrdinalIgnoreCase))
                return _accentMain;
            return FromHsl(355, 0.58, 0.74);
        }
        if (isSemantic) return ColorFromHsl(hsl);
        if (hsl.L > 0.82)
            return FromHsl(356, 0.34, Math.Clamp(hsl.L - 0.015, 0.84, 0.91));
        return FromHsl(356, 0.24, Math.Clamp(hsl.L - 0.03, 0.62, 0.82));
    }

    private static Color ImageLightBorder(Hsl hsl, string hex, bool isAccent, bool isSemantic)
    {
        if (isAccent)
        {
            if (hex.Equals("5B7CFA", StringComparison.OrdinalIgnoreCase))
                return _accentMain;
            return WithAlpha(_accentMain, 0.58);
        }
        if (isSemantic) return WithAlpha(ColorFromHsl(hsl), 0.60);
        return Color.FromArgb(0x2E, 0x0F, 0x17, 0x2A);
    }

    private static Color DarkNeutral(Color orig, Hsl hsl, string role)
    {
        if (role == "Foreground" && hsl.L > 0.82) return orig;
        if (role == "Stroke")
        {
            if (hsl.L >= 0.82) return FromHsl(220, 0.12, 0.62);
            return FromHsl(hsl.H, Math.Min(hsl.S, 0.30), Math.Clamp(0.60 + (hsl.L - 0.30) * 0.27, 0.58, 0.76));
        }
        if (hsl.L <= 0.22) return FromHsl(220, 0.18, 0.92);
        if (hsl.L <= 0.45) return FromHsl(hsl.H, Math.Min(hsl.S, 0.22), 0.80);
        if (hsl.L <= 0.68) return FromHsl(hsl.H, Math.Min(hsl.S, 0.20), 0.68);
        return FromHsl(220, 0.14, 0.55);
    }

    private static Color RedNeutral(Color orig, Hsl hsl, string role, bool isSemantic)
    {
        if (isSemantic) return ColorFromHsl(hsl);
        if (role == "Foreground" && hsl.L > 0.82) return orig;
        if (role == "Stroke" && hsl.L >= 0.80) return FromHsl(355, 0.20, 0.58);
        if (hsl.L <= 0.22) return FromHsl(350, 0.22, 0.14);
        if (hsl.L <= 0.45) return FromHsl(350, 0.15, Math.Clamp(hsl.L * 0.95, 0.30, 0.42));
        if (hsl.L <= 0.70) return FromHsl(350, 0.12, Math.Clamp(hsl.L * 0.88, 0.40, 0.58));
        return FromHsl(350, 0.10, 0.60);
    }

    private static Color ImageLightNeutral(Color orig, Hsl hsl, string role, bool isSemantic)
    {
        if (isSemantic) return ColorFromHsl(hsl);
        if (role == "Foreground" && hsl.L > 0.82) return orig;
        if (role == "Stroke" && hsl.L >= 0.82) return FromHsl(220, 0.14, 0.55);
        if (hsl.L <= 0.22) return FromHsl(hsl.H, Math.Min(hsl.S, 0.25), Math.Max(0.08, hsl.L * 0.85));
        if (hsl.L <= 0.50) return FromHsl(hsl.H, Math.Min(hsl.S, 0.25), Math.Max(0.30, hsl.L - 0.10));
        if (hsl.L <= 0.70) return FromHsl(hsl.H, Math.Min(hsl.S, 0.20), Math.Max(0.42, hsl.L - 0.12));
        return FromHsl(220, 0.12, 0.58);
    }

    private static Color ColorFromHsl(Hsl hsl) => FromHsl(hsl.H, hsl.S, hsl.L);

    private static Hsl ToHsl(Color c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        double max = Math.Max(r, Math.Max(g, b));
        double min = Math.Min(r, Math.Min(g, b));
        double l = (max + min) / 2.0;
        double h = 0, s = 0;
        if (Math.Abs(max - min) > 1e-9)
        {
            double d = max - min;
            s = l > 0.5 ? d / (2.0 - max - min) : d / (max + min);
            if (Math.Abs(max - r) < 1e-9)
                h = (g - b) / d + (g < b ? 6 : 0);
            else if (Math.Abs(max - g) < 1e-9)
                h = (b - r) / d + 2;
            else
                h = (r - g) / d + 4;
            h *= 60;
        }
        if (h < 0) h += 360;
        return new Hsl(h, s, l);
    }

    private static Color FromHsl(double h, double s, double l, byte alpha = 255)
    {
        h = ((h % 360) + 360) % 360;
        s = Math.Clamp(s, 0, 1);
        l = Math.Clamp(l, 0, 1);
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        double m = l - c / 2.0;
        double rp, gp, bp;
        if (h < 60) { rp = c; gp = x; bp = 0; }
        else if (h < 120) { rp = x; gp = c; bp = 0; }
        else if (h < 180) { rp = 0; gp = c; bp = x; }
        else if (h < 240) { rp = 0; gp = x; bp = c; }
        else if (h < 300) { rp = x; gp = 0; bp = c; }
        else { rp = c; gp = 0; bp = x; }
        return Color.FromArgb(alpha,
            (byte)Math.Clamp((int)Math.Round((rp + m) * 255), 0, 255),
            (byte)Math.Clamp((int)Math.Round((gp + m) * 255), 0, 255),
            (byte)Math.Clamp((int)Math.Round((bp + m) * 255), 0, 255));
    }

    private static Color Blend(Color a, Color b, double t)
    {
        t = Math.Clamp(t, 0, 1);
        return Color.FromArgb(
            (byte)Math.Round(a.A + (b.A - a.A) * t),
            (byte)Math.Round(a.R + (b.R - a.R) * t),
            (byte)Math.Round(a.G + (b.G - a.G) * t),
            (byte)Math.Round(a.B + (b.B - a.B) * t));
    }

    private static Color WithAlpha(Color c, double alpha)
    {
        return Color.FromArgb((byte)Math.Clamp((int)Math.Round(alpha * 255), 0, 255), c.R, c.G, c.B);
    }
}