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

            if (Lists.Count == 0)
            {
                Seed();
            }
            else if (RefreshSampleTexts())
            {
                Save();
            }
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

    private static readonly (string TitleKey, string? NotesKey)[] SeedTaskDefs =
    {
        ("SeedTask1Title", "SeedTask1Notes"),
        ("SeedTask2Title", "SeedTask2Notes"),
        ("SeedTask3Title", null),
        ("SeedTask4Title", null)
    };

    private static bool MatchesAnyLanguage(string? value, string key)
        => value == Localization.ForLanguage(key, false) || value == Localization.ForLanguage(key, true);

    /// <summary>
    /// 让未被用户修改过的内置示例清单 / 示例任务标题与备注跟随界面语言切换。
    /// 用户改过名称或内容的示例会被视为用户数据，保持原样不覆盖。
    /// </summary>
    public static bool RefreshSampleTexts()
    {
        var changed = false;

        foreach (var list in Lists)
        {
            string? key = null;
            if (list.Color == "#5B7CFA" && MatchesAnyLanguage(list.Name, "SeedWorkList")) key = "SeedWorkList";
            else if (list.Color == "#22B8A6" && MatchesAnyLanguage(list.Name, "SeedLifeList")) key = "SeedLifeList";

            if (key == null) continue;
            var target = Localization.T(key);
            if (list.Name == target) continue;
            list.Name = target;
            changed = true;
        }

        foreach (var task in Tasks)
        {
            foreach (var def in SeedTaskDefs)
            {
                if (!MatchesAnyLanguage(task.Title, def.TitleKey)) continue;

                var title = Localization.T(def.TitleKey);
                if (task.Title != title)
                {
                    task.Title = title;
                    changed = true;
                }

                if (def.NotesKey != null && MatchesAnyLanguage(task.Notes, def.NotesKey))
                {
                    var notes = Localization.T(def.NotesKey);
                    if (task.Notes != notes)
                    {
                        task.Notes = notes;
                        changed = true;
                    }
                }

                break;
            }
        }

        return changed;
    }

    private static void Seed()
    {
        var work = new TodoList { Name = Localization.T("SeedWorkList"), Color = "#5B7CFA" };
        var life = new TodoList { Name = Localization.T("SeedLifeList"), Color = "#22B8A6" };
        Lists.Clear();
        Lists.Add(work);
        Lists.Add(life);

        Tasks.Clear();
        Tasks.Add(new TodoItem
        {
            Title = Localization.T("SeedTask1Title"),
            Notes = Localization.T("SeedTask1Notes"),
            ListId = work.Id,
            DueDate = DateTime.Today,
            Priority = 3,
            CreatedAt = DateTime.Now.AddMinutes(-40)
        });
        Tasks.Add(new TodoItem
        {
            Title = Localization.T("SeedTask2Title"),
            Notes = Localization.T("SeedTask2Notes"),
            ListId = work.Id,
            DueDate = DateTime.Today,
            Priority = 2,
            CreatedAt = DateTime.Now.AddMinutes(-30)
        });
        Tasks.Add(new TodoItem
        {
            Title = Localization.T("SeedTask3Title"),
            ListId = life.Id,
            DueDate = DateTime.Today.AddDays(1),
            CreatedAt = DateTime.Now.AddMinutes(-20)
        });
        var done = new TodoItem
        {
            Title = Localization.T("SeedTask4Title"),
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
