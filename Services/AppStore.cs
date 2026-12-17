using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using TodoApp.Models;

namespace TodoApp.Services;

public static class AppPaths
{
    public static readonly bool IsOverridden =
        !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("TODOAPP_DATA_DIR"));

    public static readonly string DataDir = ResolveDataDir();

    public static readonly string ImagesDir = Path.Combine(DataDir, "images");
    public static readonly string DataFile = Path.Combine(DataDir, "data.json");
    public static readonly string TrashFile = Path.Combine(DataDir, "data.json.bak");

    private static string ResolveDataDir()
    {
        // 便于调试/测试时指定独立的数据目录，正式使用时不设置该变量。
        var custom = Environment.GetEnvironmentVariable("TODOAPP_DATA_DIR");
        if (!string.IsNullOrWhiteSpace(custom))
            return custom;

        var configured = AppSettings.LoadDataDirectory();
        if (!string.IsNullOrWhiteSpace(configured))
        {
            try
            {
                Directory.CreateDirectory(configured);
                return configured;
            }
            catch
            {
                // 配置的目录不可用时回退默认目录
            }
        }

        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TodoApp");
    }
}

public class AppData
{
    public List<TodoList> Lists { get; set; } = new();
    public List<TodoItem> Tasks { get; set; } = new();
}

public static class AppStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public static ObservableCollection<TodoList> Lists { get; } = new();
    public static ObservableCollection<TodoItem> Tasks { get; } = new();

    public static void Load()
    {
        Directory.CreateDirectory(AppPaths.DataDir);
        Directory.CreateDirectory(AppPaths.ImagesDir);

        if (!File.Exists(AppPaths.DataFile))
        {
            Seed();
            Save();
            return;
        }

        try
        {
            var json = File.ReadAllText(AppPaths.DataFile);
            var data = JsonSerializer.Deserialize<AppData>(json, JsonOptions);
            Lists.Clear();
            Tasks.Clear();
            if (data?.Lists != null)
                foreach (var list in data.Lists) Lists.Add(list);
            if (data?.Tasks != null)
            {
                var normalized = false;
                foreach (var task in data.Tasks)
                {
                    task.EnsureSubscribed();
                    normalized |= NormalizeSubTasksOfCompletedTask(task);
                    Tasks.Add(task);
                }

                // 旧数据里可能存着“主任务已完成、子任务还有没勾的”，按当前规则一次性纠正。
                if (normalized) Save();
            }

            if (Lists.Count == 0) Seed();
        }
        catch
        {
            try
            {
                File.Copy(AppPaths.DataFile, AppPaths.TrashFile, true);
                File.Delete(AppPaths.DataFile);
            }
            catch
            {
                // ignore
            }

            Seed();
            Save();
        }
    }

    /// <summary>
    /// 已完成的主任务不应还挂着未完成的子任务，载入旧数据时补齐。
    /// </summary>
    private static bool NormalizeSubTasksOfCompletedTask(TodoItem task)
    {
        if (!task.IsCompleted || task.SubTasks.Count == 0) return false;

        var changed = false;
        foreach (var subTask in task.SubTasks)
        {
            if (subTask.IsCompleted) continue;
            subTask.IsCompleted = true;
            changed = true;
        }

        return changed;
    }

    public static void Save()
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            var data = new AppData
            {
                Lists = Lists.ToList(),
                Tasks = Tasks.ToList()
            };
            var json = JsonSerializer.Serialize(data, JsonOptions);
            var tmp = AppPaths.DataFile + ".tmp";
            File.WriteAllText(tmp, json);
            File.Move(tmp, AppPaths.DataFile, true);
        }
        catch
        {
            // 保存失败时不影响界面使用
        }
    }

    public static string ImportImage(string sourcePath)
    {
        Directory.CreateDirectory(AppPaths.ImagesDir);
        var ext = Path.GetExtension(sourcePath).ToLowerInvariant();
        var fileName = Guid.NewGuid().ToString("N") + ext;
        File.Copy(sourcePath, Path.Combine(AppPaths.ImagesDir, fileName), true);
        return fileName;
    }

    public static string ImportImageBytes(byte[] bytes, string extension)
    {
        Directory.CreateDirectory(AppPaths.ImagesDir);
        var ext = extension.StartsWith('.') ? extension.ToLowerInvariant() : "." + extension.ToLowerInvariant();
        if (!SupportedImageExtensions.Contains(ext)) ext = ".jpg";
        var fileName = Guid.NewGuid().ToString("N") + ext;
        File.WriteAllBytes(Path.Combine(AppPaths.ImagesDir, fileName), bytes);
        return fileName;
    }

    public static bool TryImportDataUri(string dataUri, out string fileName)
    {
        fileName = string.Empty;
        if (string.IsNullOrWhiteSpace(dataUri)) return false;

        var comma = dataUri.IndexOf(',');
        if (comma <= 0) return false;

        var header = dataUri[..comma];
        if (!header.StartsWith("data:image/", StringComparison.OrdinalIgnoreCase)) return false;
        if (header.IndexOf(";base64", StringComparison.OrdinalIgnoreCase) < 0) return false;

        var mime = header[5..];
        var semicolon = mime.IndexOf(';');
        if (semicolon >= 0) mime = mime[..semicolon];

        var ext = mime.ToLowerInvariant() switch
        {
            "image/jpeg" or "image/jpg" => ".jpg",
            "image/png" => ".png",
            "image/gif" => ".gif",
            "image/bmp" => ".bmp",
            _ => null
        };
        if (ext == null) return false;

        byte[] bytes;
        try
        {
            bytes = Convert.FromBase64String(dataUri[(comma + 1)..]);
        }
        catch
        {
            return false;
        }

        if (bytes.Length == 0 || bytes.Length > 30 * 1024 * 1024) return false;
        if (!LooksLikeImage(bytes, ext)) return false;

        try
        {
            fileName = ImportImageBytes(bytes, ext);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static bool LooksLikeImage(byte[] bytes, string ext) => ext switch
    {
        ".jpg" => bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF,
        ".png" => bytes.Length >= 4 && bytes[0] == 0x89 && bytes[1] == 0x50 && bytes[2] == 0x4E && bytes[3] == 0x47,
        ".gif" => bytes.Length >= 3 && bytes[0] == (byte)'G' && bytes[1] == (byte)'I' && bytes[2] == (byte)'F',
        ".bmp" => bytes.Length >= 2 && bytes[0] == (byte)'B' && bytes[1] == (byte)'M',
        _ => false
    };

    public static void DeleteImageFile(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName)) return;
        try
        {
            var path = Path.Combine(AppPaths.ImagesDir, fileName);
            if (File.Exists(path)) File.Delete(path);
        }
        catch
        {
            // ignore
        }
    }

    public static readonly string[] SupportedImageExtensions =
        { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff" };

    private static void Seed()
    {
        var work = new TodoList { Name = "工作", Color = "#5B7CFA" };
        var life = new TodoList { Name = "生活", Color = "#22B8A6" };
        Lists.Clear();
        Lists.Add(work);
        Lists.Add(life);

        Tasks.Clear();
        Tasks.Add(new TodoItem
        {
            Title = "欢迎使用 Todo，点开我看看详情",
            Notes = "这是一款轻量的本地待办应用：\n· 左侧切换智能清单与自定义清单\n· 在详情里设置到期日、优先级\n· 图片可以直接拖进来",
            ListId = work.Id,
            DueDate = DateTime.Today,
            Priority = 3,
            CreatedAt = DateTime.Now.AddMinutes(-40)
        });
        Tasks.Add(new TodoItem
        {
            Title = "给任务添加一张图片",
            Notes = "任务详情 → 图片附件 → 添加图片，或把图片文件拖拽到详情面板。",
            ListId = work.Id,
            DueDate = DateTime.Today,
            Priority = 2,
            CreatedAt = DateTime.Now.AddMinutes(-30)
        });
        Tasks.Add(new TodoItem
        {
            Title = "规划明天的三件重要小事",
            ListId = life.Id,
            DueDate = DateTime.Today.AddDays(1),
            CreatedAt = DateTime.Now.AddMinutes(-20)
        });
        var done = new TodoItem
        {
            Title = "创建第一个任务",
            ListId = work.Id,
            IsCompleted = true,
            CompletedAt = DateTime.Now.AddMinutes(-10),
            CreatedAt = DateTime.Now.AddHours(-2)
        };
        Tasks.Add(done);

        var sample = CopySampleImage();
        if (sample != null && Tasks.Count > 1)
        {
            Tasks[1].Images.Add(sample);
        }
    }

    private static string? CopySampleImage()
    {
        try
        {
            var uri = new Uri("pack://application:,,,/Assets/sample.jpg", UriKind.Absolute);
            var info = System.Windows.Application.GetResourceStream(uri);
            if (info?.Stream == null) return null;

            var fileName = Guid.NewGuid().ToString("N") + ".jpg";
            using var file = File.Create(Path.Combine(AppPaths.ImagesDir, fileName));
            info.Stream.CopyTo(file);
            return fileName;
        }
        catch
        {
            return null;
        }
    }
}
