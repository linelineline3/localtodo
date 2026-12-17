using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using TodoApp.Services;
using Localization = TodoApp.Services.Localization;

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
    // values: [0] DueDate, [1] IsCompleted
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length == 0 || values[0] is not DateTime date) return string.Empty;

        // 已完成的任务不再提示逾期，仅显示日期，避免“做完了还欠着”的误导。
        if (values.Length > 1 && values[1] is bool completed && completed)
            return Localization.FormatDate(date, "MonthDayFormat");

        var delta = (date.Date - DateTime.Today).Days;
        return delta switch
        {
            < 0 => Localization.OverdueText(-delta),
            0 => Localization.T("Today"),
            1 => Localization.T("Tomorrow"),
            2 => Localization.T("DayAfterTomorrow"),
            _ => Localization.FormatDate(date, "MonthDayFormat")
        };
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DueFullTextConverter : IMultiValueConverter
{
    // values: [0] DueDate, [1] IsCompleted
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        if (values.Length == 0 || values[0] is not DateTime date) return Localization.T("DueNotSet");

        if (values.Length > 1 && values[1] is bool completed && completed)
            return Localization.FormatDate(date, "MonthDayWeekFormat");

        var delta = (date.Date - DateTime.Today).Days;
        var prefix = delta switch
        {
            < 0 => Localization.OverdueText(-delta) + " · ",
            0 => Localization.T("Today") + " · ",
            1 => Localization.T("Tomorrow") + " · ",
            2 => Localization.T("DayAfterTomorrow") + " · ",
            _ => string.Empty
        };
        return prefix + Localization.FormatDate(date, "MonthDayWeekFormat");
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DueBrushConverter : IMultiValueConverter
{
    // values: [0] DueDate, [1] IsCompleted
    public object Convert(object[] values, Type targetType, object? parameter, CultureInfo culture)
    {
        var normal = ThemeManager.BrushFor("#8B94A9", "Foreground");
        if (values.Length == 0 || values[0] is not DateTime date) return normal;
        if (values.Length > 1 && values[1] is bool completed && completed) return normal;

        var delta = (date.Date - DateTime.Today).Days;
        return delta < 0
            ? ThemeManager.BrushFor("#E5484D", "Foreground")
            : delta == 0
                ? ThemeManager.BrushFor("#F59E0B", "Foreground")
                : normal;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PriorityTextConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int p and > 0 ? Localization.PriorityName(p) : "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PriorityForegroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is int p
            ? p switch
            {
                3 => ThemeManager.BrushFor("#E5484D", "Foreground"),
                2 => ThemeManager.BrushFor("#E8890C", "Foreground"),
                1 => ThemeManager.BrushFor("#3B82F6", "Foreground"),
                _ => ThemeManager.BrushFor("#A5ADBF", "Foreground")
            }
            : ThemeManager.BrushFor("#A5ADBF", "Foreground");
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PriorityBackgroundConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is int p
            ? p switch
            {
                3 => ThemeManager.BrushFor("#FDEDEE", "Background"),
                2 => ThemeManager.BrushFor("#FEF4E4", "Background"),
                1 => ThemeManager.BrushFor("#EBF2FE", "Background"),
                _ => ThemeManager.BrushFor("#F3F6FB", "Background")
            }
            : ThemeManager.BrushFor("#F3F6FB", "Background");
    }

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
        return Localization.F("CreatedAt", Localization.FormatDate(date, "MonthDayTimeFormat"));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
