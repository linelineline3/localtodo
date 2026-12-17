using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using TodoApp.Models;

namespace TodoApp.Services;

public sealed class MarkdownTask
{
    public string Title { get; set; } = string.Empty;
    public string Notes { get; set; } = string.Empty;
    public string? ListName { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? DueDate { get; set; }
    public int Priority { get; set; }
    public DateTime? CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public List<string> ImagePaths { get; } = new();
    public List<string> ImageDataUris { get; } = new();
    public List<MarkdownSubTask> SubTasks { get; } = new();
}

public sealed class MarkdownSubTask
{
    public string Title { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int Priority { get; set; }
}

public sealed class MarkdownImportResult
{
    public List<MarkdownTask> Tasks { get; } = new();
}

public sealed class MarkdownExportResult
{
    public int TaskCount { get; init; }
    public int EmbeddedImageCount { get; init; }
    public int SkippedImageCount { get; init; }
}

/// <summary>
/// 任务与 Markdown 之间的转换。导出格式保持人类可读，图片以压缩后的 data URI 内嵌。
/// </summary>
public static class MarkdownService
{
    private static readonly Regex TaskLine = new(
        @"^\s{0,3}[-*+]\s+\[(?<state>[ xX])\]\s+(?<title>.+?)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex SubTaskLine = new(
        @"^\s{4,8}[-*+]\s+\[(?<state>[ xX])\]\s+(?<title>.+?)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex SubTaskPriorityLine = new(
        @"^\s{6,8}[-*+]\s*(?:优先级|[Pp]riority)\s*[：:]\s*(?<value>.+?)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex ImageLine = new(
        @"^\s*!\[[^\]]*\]\(\s*(?:<(?<angle>[^>]+)>|(?<plain>[^)\s]+))(?:\s+[""'][^""']*[""'])?\s*\)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex DataUriLine = new(
        @"^data:image/(?<type>png|jpe?g|gif|bmp);base64,(?<data>[a-z0-9+/=\s]+)$",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private static readonly string[] DateFormats =
    {
        "yyyy-MM-dd", "yyyy-M-d", "yyyy/MM/dd", "yyyy/M/d", "yyyy.MM.dd", "yyyy.M.d",
        "yyyy年M月d日", "yyyy-MM-dd HH:mm", "yyyy-M-d HH:mm", "yyyy/M/d HH:mm",
        "yyyy-MM-dd HH:mm:ss", "yyyy/M/d HH:mm:ss"
    };

    public static MarkdownExportResult Export(IEnumerable<TodoItem> tasks, IEnumerable<TodoList> lists, string path)
    {
        var taskList = tasks.ToList();
        var listArray = lists.ToList();
        var builder = new StringBuilder();
        var totalImages = taskList.Sum(t => t.Images.Count);

        builder.AppendLine("# " + Localization.T("MdTitle"));
        builder.AppendLine();
        builder.AppendLine(Localization.F("MdExportSummary", DateTime.Now.ToString("yyyy-MM-dd HH:mm"), taskList.Count));
        if (totalImages > 0)
            builder.AppendLine(Localization.T("MdImageNote"));
        builder.AppendLine(Localization.T("MdEditNote"));
        builder.AppendLine();

        var groups = new List<(string Name, List<TodoItem> Items)>();
        foreach (var list in listArray)
        {
            var items = taskList.Where(t => t.ListId == list.Id).ToList();
            if (items.Count > 0) groups.Add((list.Name, items));
        }

        var orphans = taskList.Where(t => listArray.All(l => l.Id != t.ListId)).ToList();
        if (orphans.Count > 0) groups.Add((Localization.T("Uncategorized"), orphans));

        var embedded = 0;
        var skipped = 0;
        var sep = Localization.IsEnglish ? ": " : "：";

        foreach (var (name, items) in groups)
        {
            builder.AppendLine($"## {name}");
            builder.AppendLine();

            foreach (var task in items.OrderBy(t => t.IsCompleted).ThenBy(t => t.CreatedAt))
            {
                var title = task.Title.Replace('\r', ' ').Replace('\n', ' ').Trim();
                builder.AppendLine($"- [{(task.IsCompleted ? "x" : " ")}] {title}");

                if (task.DueDate.HasValue)
                    builder.AppendLine($"  - {Localization.T("MdDue")}{sep}{task.DueDate.Value:yyyy-MM-dd}");
                if (task.Priority > 0)
                    builder.AppendLine($"  - {Localization.T("MdPriority")}{sep}{Localization.PriorityName(task.Priority)}");
                if (task.CreatedAt != default)
                    builder.AppendLine($"  - {Localization.T("MdCreated")}{sep}{task.CreatedAt:yyyy-MM-dd HH:mm}");
                if (task.CompletedAt.HasValue)
                    builder.AppendLine($"  - {Localization.T("MdCompleted")}{sep}{task.CompletedAt.Value:yyyy-MM-dd HH:mm}");

                if (!string.IsNullOrWhiteSpace(task.Notes))
                {
                    foreach (var line in task.Notes.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
                        builder.AppendLine("  > " + line);
                }

                foreach (var subTask in task.SubTasks)
                {
                    var subTitle = subTask.Title.Replace('\r', ' ').Replace('\n', ' ').Trim();
                    builder.AppendLine($"    - [{(subTask.IsCompleted ? "x" : " ")}] {subTitle}");
                    if (subTask.Priority > 0)
                        builder.AppendLine($"      - {Localization.T("MdPriority")}{sep}{Localization.PriorityName(subTask.Priority)}");
                }

                foreach (var image in task.Images)
                {
                    var imagePath = Path.Combine(AppPaths.ImagesDir, image);
                    var compressed = ImageCompressor.Compress(imagePath);
                    if (compressed == null)
                    {
                        skipped++;
                        continue;
                    }

                    builder.AppendLine($"  ![{Localization.T("MdImageAlt")}]({compressed.DataUri})");
                    embedded++;
                }

                builder.AppendLine();
            }
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(true));
        return new MarkdownExportResult
        {
            TaskCount = taskList.Count,
            EmbeddedImageCount = embedded,
            SkippedImageCount = skipped
        };
    }

    /// <summary>
    /// 把任务原图另存到指定目录下的「文件名-原图」子文件夹，返回成功复制的张数。
    /// </summary>
    public static int ExportOriginalImages(IEnumerable<TodoItem> tasks, string markdownPath, string targetRoot)
    {
        if (string.IsNullOrWhiteSpace(targetRoot)) return 0;

        var folder = Path.Combine(targetRoot,
            Path.GetFileNameWithoutExtension(markdownPath) + Localization.T("MdOriginalsSuffix"));
        Directory.CreateDirectory(folder);

        var index = 0;
        var copied = 0;

        foreach (var task in tasks)
        {
            foreach (var image in task.Images)
            {
                var source = Path.Combine(AppPaths.ImagesDir, image);
                if (!File.Exists(source)) continue;

                index++;
                var destination = Path.Combine(folder,
                    $"{index:000}-{SanitizeFileName(task.Title)}{Path.GetExtension(image)}");
                try
                {
                    File.Copy(source, destination, true);
                    copied++;
                }
                catch
                {
                    // 单张失败不影响其余图片
                }
            }
        }

        return copied;
    }

    public static MarkdownImportResult Parse(string text, string? baseDirectory = null)
    {
        var result = new MarkdownImportResult();
        if (string.IsNullOrWhiteSpace(text)) return result;

        string? listName = null;
        MarkdownTask? current = null;
        MarkdownSubTask? lastSubTask = null;
        var noteLines = new List<string>();

        void Flush()
        {
            if (current == null) return;

            var notes = string.Join("\n", noteLines).Trim();
            if (notes.Length > 0) current.Notes = notes;
            if (!string.IsNullOrWhiteSpace(current.Title)) result.Tasks.Add(current);

            current = null;
            lastSubTask = null;
            noteLines.Clear();
        }

        foreach (var raw in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var trimmed = raw.Trim();
            if (trimmed.Length == 0) continue;

            if (trimmed.StartsWith("## ", StringComparison.Ordinal))
            {
                Flush();
                listName = trimmed[3..].Trim().TrimEnd('#').Trim();
                if (listName.Length == 0) listName = null;
                continue;
            }

            if (trimmed.StartsWith("# ", StringComparison.Ordinal))
            {
                Flush();
                continue;
            }

            var subTaskMatch = SubTaskLine.Match(raw);
            if (subTaskMatch.Success && current != null)
            {
                var subTask = new MarkdownSubTask
                {
                    Title = subTaskMatch.Groups["title"].Value.Trim(),
                    IsCompleted = subTaskMatch.Groups["state"].Value.Trim()
                        .Equals("x", StringComparison.OrdinalIgnoreCase)
                };
                current.SubTasks.Add(subTask);
                lastSubTask = subTask;
                continue;
            }

            var subTaskPriorityMatch = SubTaskPriorityLine.Match(raw);
            if (subTaskPriorityMatch.Success && lastSubTask != null)
            {
                lastSubTask.Priority = ParsePriority(subTaskPriorityMatch.Groups["value"].Value);
                continue;
            }

            var match = TaskLine.Match(raw);
            if (match.Success)
            {
                Flush();
                current = new MarkdownTask
                {
                    Title = match.Groups["title"].Value.Trim(),
                    IsCompleted = match.Groups["state"].Value.Trim()
                        .Equals("x", StringComparison.OrdinalIgnoreCase),
                    ListName = listName
                };
                lastSubTask = null;
                continue;
            }

            if (current == null) continue;

            var imageMatch = ImageLine.Match(trimmed);
            if (imageMatch.Success)
            {
                var value = imageMatch.Groups["angle"].Success
                    ? imageMatch.Groups["angle"].Value
                    : imageMatch.Groups["plain"].Value;
                AddImage(current, value.Trim(), baseDirectory);
                continue;
            }

            if (trimmed.StartsWith(">", StringComparison.Ordinal))
            {
                var note = trimmed[1..];
                if (note.StartsWith(" ", StringComparison.Ordinal)) note = note[1..];
                noteLines.Add(note);
                continue;
            }

            if (trimmed.StartsWith("- ", StringComparison.Ordinal) || trimmed.StartsWith("* ", StringComparison.Ordinal))
            {
                TryHandleMeta(current, trimmed[2..].Trim());
                continue;
            }

            if (raw.StartsWith("  ", StringComparison.Ordinal) || raw.StartsWith('\t'))
                noteLines.Add(trimmed);
        }

        Flush();
        return result;
    }

    private static void AddImage(MarkdownTask task, string value, string? baseDirectory)
    {
        if (string.IsNullOrWhiteSpace(value)) return;

        if (value.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
        {
            if (DataUriLine.IsMatch(value)) task.ImageDataUris.Add(value);
            return;
        }

        if (value.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            value.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            return;

        try
        {
            string? full = null;
            if (value.StartsWith("file://", StringComparison.OrdinalIgnoreCase) &&
                Uri.TryCreate(value, UriKind.Absolute, out var fileUri) && fileUri.IsFile)
            {
                full = fileUri.LocalPath;
            }
            else
            {
                var decoded = Uri.UnescapeDataString(value).Replace('/', Path.DirectorySeparatorChar);
                full = Path.IsPathRooted(decoded)
                    ? decoded
                    : Path.GetFullPath(Path.Combine(baseDirectory ?? Directory.GetCurrentDirectory(), decoded));
            }

            var extension = Path.GetExtension(full).ToLowerInvariant();
            if (File.Exists(full) && AppStore.SupportedImageExtensions.Contains(extension))
                task.ImagePaths.Add(full);
        }
        catch
        {
            // 路径无效时忽略这张图片
        }
    }

    private static void TryHandleMeta(MarkdownTask task, string content)
    {
        var separator = content.IndexOfAny(new[] { '：', ':' });
        if (separator <= 0) return;

        var key = content[..separator].Trim();
        var value = content[(separator + 1)..].Trim();

        // 中英文导出文件的元信息键都识别，保证切换语言后旧文件仍可导入。
        switch (key.ToLowerInvariant())
        {
            case "到期":
            case "截止":
            case "截止日期":
            case "due":
            case "due date":
            case "duedate":
                task.DueDate = ParseDate(value);
                break;

            case "优先级":
            case "priority":
                task.Priority = ParsePriority(value);
                break;

            case "创建":
            case "创建时间":
            case "created":
            case "created at":
            case "createdat":
                task.CreatedAt = ParseDate(value);
                break;

            case "完成":
            case "完成时间":
            case "completed":
            case "completed at":
            case "completedat":
                task.CompletedAt = ParseDate(value);
                break;

            case "清单":
            case "所属清单":
            case "list":
                if (!string.IsNullOrWhiteSpace(value)) task.ListName = value;
                break;

            case "备注":
            case "笔记":
            case "notes":
            case "note":
            case "remark":
                task.Notes = value;
                break;
        }
    }

    private static int ParsePriority(string value) => value.Trim().ToLowerInvariant() switch
    {
        "高" or "高优先级" or "high" or "high priority" or "3" => 3,
        "中" or "中优先级" or "medium" or "medium priority" or "2" => 2,
        "低" or "低优先级" or "low" or "low priority" or "1" => 1,
        _ => 0
    };

    private static DateTime? ParseDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var text = value.Trim();
        if (DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var exact))
            return exact;

        if (DateTime.TryParse(text, CultureInfo.GetCultureInfo("zh-CN"),
                DateTimeStyles.None, out var relaxed))
            return relaxed;

        if (DateTime.TryParse(text, CultureInfo.GetCultureInfo("en-US"),
                DateTimeStyles.None, out var english))
            return english;

        return null;
    }

    private static string SanitizeFileName(string? title)
    {
        var fallback = Localization.T("MdFallbackTaskName");
        var text = (title ?? string.Empty).Trim();
        if (text.Length == 0) text = fallback;

        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(text.Select(c => invalid.Contains(c) ? '_' : c).ToArray())
            .Trim()
            .TrimEnd('.', ' ');
        if (cleaned.Length == 0) cleaned = fallback;
        return cleaned.Length > 30 ? cleaned[..30] : cleaned;
    }
}

