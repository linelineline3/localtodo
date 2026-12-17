using System.IO;
using System.Text.Json;

namespace TodoApp.Services;

public sealed class AppSettingsData
{
    public string? DataDirectory { get; set; }
    public string? Language { get; set; }
    public string? Theme { get; set; }
    public string? ThemeImage { get; set; }
}

/// <summary>
/// 应用级配置，保存在默认 AppData 目录，不随用户选择的数据目录移动。
/// </summary>
public static class AppSettings
{
    private static readonly string ConfigDirectory = ResolveConfigDirectory();
    private static readonly string ConfigFile = Path.Combine(ConfigDirectory, "settings.json");

    public static string ConfigFilePath => ConfigFile;

    public static string ThemeDirectory => Path.Combine(Path.GetDirectoryName(ConfigFile)!, "theme");

    private static string ResolveConfigDirectory()
    {
        // 测试/便携场景可单独指定配置目录，正式使用时不设置该变量。
        var custom = Environment.GetEnvironmentVariable("TODOAPP_CONFIG_DIR");
        if (!string.IsNullOrWhiteSpace(custom)) return custom;

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TodoApp");
    }

    private static AppSettingsData Load()
    {
        try
        {
            if (!File.Exists(ConfigFile)) return new AppSettingsData();
            return JsonSerializer.Deserialize<AppSettingsData>(File.ReadAllText(ConfigFile))
                   ?? new AppSettingsData();
        }
        catch
        {
            return new AppSettingsData();
        }
    }

    private static void Save(AppSettingsData settings)
    {
        Directory.CreateDirectory(ConfigDirectory);
        var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
        var temp = ConfigFile + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, ConfigFile, true);
    }

    public static string? LoadDataDirectory()
    {
        var directory = Load().DataDirectory;
        return string.IsNullOrWhiteSpace(directory) ? null : directory.Trim();
    }

    public static void SaveDataDirectory(string directory)
    {
        var settings = Load();
        settings.DataDirectory = directory;
        Save(settings);
    }

    /// <summary>返回 "system" / "zh-CN" / "en-US"；未设置时返回 "system"。</summary>
    public static string LoadLanguage()
        => Localization.NormalizeSetting(Load().Language);

    public static void SaveLanguage(string language)
    {
        var settings = Load();
        settings.Language = Localization.NormalizeSetting(language);
        Save(settings);
    }

    public static string LoadTheme() => ThemeManager.NormalizeSetting(Load().Theme);

    public static void SaveTheme(string theme)
    {
        var settings = Load();
        settings.Theme = ThemeManager.NormalizeSetting(theme);
        Save(settings);
    }

    public static string? LoadThemeImage() => Load().ThemeImage;

    public static void SaveThemeImage(string? imageFile)
    {
        var settings = Load();
        settings.ThemeImage = string.IsNullOrWhiteSpace(imageFile) ? null : imageFile;
        Save(settings);
    }
}