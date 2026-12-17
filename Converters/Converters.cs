using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TodoApp.Services;

namespace TodoApp.Converters;

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var flag = value is bool b && b;
        if (parameter?.ToString() == "invert") flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value is not null && !(value is string s && s.Length == 0);
        if (parameter?.ToString() == "invert") visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class IntToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var count = value is int i ? i : 0;
        var visible = count > 0;
        if (parameter?.ToString() == "invert") visible = !visible;
        return visible ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DueTextConverter : IMultiValueConverter
{
    private static readonly CultureInfo Zh = CultureInfo.GetCultureInfo("zh-CN");

    // values: [0] DueDate, [1] IsCompleted
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length == 0 || values[0] is not DateTime date) return string.Empty;

        // 已完成的任务不再提示逾期，仅显示日期，避免“做完了还欠着”的误导。
        if (values.Length > 1 && values[1] is bool completed && completed)
            return date.ToString("M月d日", Zh);

        var delta = (date.Date - DateTime.Today).Days;
        return delta switch
        {
            < 0 => $"逾期 {(DateTime.Today - date.Date).Days} 天",
            0 => "今天",
            1 => "明天",
            2 => "后天",
            _ => date.ToString("M月d日", Zh)
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DueFullTextConverter : IMultiValueConverter
{
    private static readonly CultureInfo Zh = CultureInfo.GetCultureInfo("zh-CN");

    // values: [0] DueDate, [1] IsCompleted
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length == 0 || values[0] is not DateTime date) return "未设置";

        if (values.Length > 1 && values[1] is bool completed && completed)
            return date.ToString("M月d日 dddd", Zh);

        var delta = (date.Date - DateTime.Today).Days;
        var prefix = delta switch
        {
            < 0 => $"逾期 {(DateTime.Today - date.Date).Days} 天 · ",
            0 => "今天 · ",
            1 => "明天 · ",
            2 => "后天 · ",
            _ => string.Empty
        };
        return prefix + date.ToString("M月d日 dddd", Zh);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DueBrushConverter : IMultiValueConverter
{
    private static readonly SolidColorBrush Overdue = new((Color)ColorConverter.ConvertFromString("#E5484D"));
    private static readonly SolidColorBrush Today = new((Color)ColorConverter.ConvertFromString("#F59E0B"));
    private static readonly SolidColorBrush Normal = new((Color)ColorConverter.ConvertFromString("#8B94A9"));

    // values: [0] DueDate, [1] IsCompleted
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length == 0 || values[0] is not DateTime date) return Normal;
        if (values.Length > 1 && values[1] is bool completed && completed) return Normal;

        var delta = (date.Date - DateTime.Today).Days;
        return delta < 0 ? Overdue : delta == 0 ? Today : Normal;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PriorityTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int p ? p switch { 3 => "高", 2 => "中", 1 => "低", _ => "" } : "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PriorityForegroundConverter : IValueConverter
{
    private static readonly SolidColorBrush High = new((Color)ColorConverter.ConvertFromString("#E5484D"));
    private static readonly SolidColorBrush Mid = new((Color)ColorConverter.ConvertFromString("#E8890C"));
    private static readonly SolidColorBrush Low = new((Color)ColorConverter.ConvertFromString("#3B82F6"));
    private static readonly SolidColorBrush None = new((Color)ColorConverter.ConvertFromString("#A5ADBF"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int p ? p switch { 3 => High, 2 => Mid, 1 => Low, _ => None } : None;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PriorityBackgroundConverter : IValueConverter
{
    private static readonly SolidColorBrush High = new((Color)ColorConverter.ConvertFromString("#FDEDEE"));
    private static readonly SolidColorBrush Mid = new((Color)ColorConverter.ConvertFromString("#FEF4E4"));
    private static readonly SolidColorBrush Low = new((Color)ColorConverter.ConvertFromString("#EBF2FE"));
    private static readonly SolidColorBrush None = new((Color)ColorConverter.ConvertFromString("#F3F6FB"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int p ? p switch { 3 => High, 2 => Mid, 1 => Low, _ => None } : None;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class ImageThumbConverter : IValueConverter
{
    private static readonly Dictionary<string, BitmapImage> Cache = new();
    private static readonly object Gate = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string name || string.IsNullOrWhiteSpace(name)) return null;
        var path = Path.IsPathRooted(name) ? name : Path.Combine(AppPaths.ImagesDir, name);
        if (!File.Exists(path)) return null;

        var width = 320;
        if (parameter != null && int.TryParse(parameter.ToString(), out var w)) width = w;
        var key = path + "|" + width;

        lock (Gate)
        {
            if (Cache.TryGetValue(key, out var cached)) return cached;
        }

        try
        {
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.CreateOptions = BitmapCreateOptions.IgnoreImageCache;
            image.DecodePixelWidth = width;
            image.UriSource = new Uri(path, UriKind.Absolute);
            image.EndInit();
            image.Freeze();
            lock (Gate)
            {
                Cache[key] = image;
            }
            return image;
        }
        catch
        {
            return null;
        }
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class CreatedTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not DateTime date) return string.Empty;
        return "创建于 " + date.ToString("M月d日 HH:mm", CultureInfo.GetCultureInfo("zh-CN"));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
