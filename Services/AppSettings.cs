using System.IO;
using System.Text.Json;

namespace TodoApp.Services;

public sealed class AppSettingsData
{
    public string? DataDirectory { get; set; }
}

/// <summary>
/// 应用级配置，保存在默认 AppData 目录，不随用户选择的数据目录移动。
/// </summary>
public static class AppSettings
{
    private static readonly string ConfigDirectory = ResolveConfigDirectory();
    private static readonly string ConfigFile = Path.Combine(ConfigDirectory, "settings.json");

    public static string ConfigFilePath => ConfigFile;

    private static string ResolveConfigDirectory()
    {
        // 测试/便携场景可单独指定配置目录，正式使用时不设置该变量。
        var custom = Environment.GetEnvironmentVariable("TODOAPP_CONFIG_DIR");
        if (!string.IsNullOrWhiteSpace(custom)) return custom;

        return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TodoApp");
    }

    public static string? LoadDataDirectory()
    {
        try
        {
            if (!File.Exists(ConfigFile)) return null;
            var settings = JsonSerializer.Deserialize<AppSettingsData>(File.ReadAllText(ConfigFile));
            var directory = settings?.DataDirectory;
            return string.IsNullOrWhiteSpace(directory) ? null : directory.Trim();
        }
        catch
        {
            return null;
        }
    }

    public static void SaveDataDirectory(string directory)
    {
        Directory.CreateDirectory(ConfigDirectory);
        var json = JsonSerializer.Serialize(new AppSettingsData { DataDirectory = directory },
            new JsonSerializerOptions { WriteIndented = true });
        var temp = ConfigFile + ".tmp";
        File.WriteAllText(temp, json);
        File.Move(temp, ConfigFile, true);
    }
}
