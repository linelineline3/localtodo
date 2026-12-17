using System.IO;
using System.Text.Json;

namespace TodoApp.Services;

public static class DataDirectoryService
{
    public static bool HasData(string directory)
        => File.Exists(Path.Combine(directory, "data.json"));

    public static bool IsValidData(string directory)
    {
        try
        {
            var path = Path.Combine(directory, "data.json");
            if (!File.Exists(path)) return false;
            var data = JsonSerializer.Deserialize<AppData>(File.ReadAllText(path));
            return data != null && (data.Tasks.Count > 0 || data.Lists.Count > 0);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// 复制当前任务的 JSON 与图片到新目录。只复制数据，不复制 settings.json。
    /// </summary>
    public static void CopyData(string source, string target)
    {
        Directory.CreateDirectory(target);

        foreach (var name in new[] { "data.json", "data.json.bak" })
        {
            var from = Path.Combine(source, name);
            if (File.Exists(from))
                File.Copy(from, Path.Combine(target, name), true);
        }

        var sourceImages = Path.Combine(source, "images");
        if (!Directory.Exists(sourceImages)) return;

        var targetImages = Path.Combine(target, "images");
        Directory.CreateDirectory(targetImages);
        foreach (var file in Directory.GetFiles(sourceImages))
            File.Copy(file, Path.Combine(targetImages, Path.GetFileName(file)), true);
    }
}
