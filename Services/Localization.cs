using System.ComponentModel;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Markup;

namespace TodoApp.Services;

/// <summary>
/// 轻量的双语本地化中心：界面语言支持跟随系统 / 简体中文 / English。
/// 通过动态绑定和 LanguageChanged 事件支持运行时即时切换，无需重启。
/// </summary>
public static class Localization
{
    public const string SystemCode = "system";
    public const string ChineseCode = "zh-CN";
    public const string EnglishCode = "en-US";

    private static readonly Dictionary<string, (string Zh, string En)> Entries = new()
    {
        // ==================== 通用 / 对话框 ====================
        ["Ok"] = ("确定", "OK"),
        ["Cancel"] = ("取消", "Cancel"),
        ["GotIt"] = ("知道了", "Got It"),
        ["Confirm"] = ("确认操作", "Confirm"),
        ["InputTitle"] = ("标题", "Title"),
        ["InputSubtitle"] = ("说明", "Description"),
        ["InputPlaceholder"] = ("请输入名称", "Enter a name"),

        // ==================== 主窗口：标题栏 ====================
        ["LocalBadge"] = ("本地版", "Local"),
        ["Saved"] = ("已保存", "Saved"),
        ["SavedAt"] = ("已保存 {0}", "Saved {0}"),
        ["Minimize"] = ("最小化", "Minimize"),
        ["Maximize"] = ("最大化", "Maximize"),
        ["Close"] = ("关闭", "Close"),

        // ==================== 主窗口：左侧导航 ====================
        ["SearchPlaceholder"] = ("搜索任务", "Search tasks"),
        ["SmartLists"] = ("智能清单", "Smart Lists"),
        ["Today"] = ("今天", "Today"),
        ["Important"] = ("重要", "Important"),
        ["Planned"] = ("计划中", "Planned"),
        ["AllTasks"] = ("全部任务", "All Tasks"),
        ["Completed"] = ("已完成", "Completed"),
        ["MyLists"] = ("我的清单", "My Lists"),
        ["TipNewList"] = ("新建清单", "New list"),
        ["TipSettings"] = ("数据保存位置与偏好", "Data location and preferences"),
        ["Settings"] = ("设置", "Settings"),
        ["TipImportExport"] = ("导入或导出 Markdown", "Import or export Markdown"),
        ["ImportExport"] = ("导入 / 导出", "Import / Export"),
        ["TodayProgress"] = ("今日进度", "Today's Progress"),
        ["TodayProgressHint"] = ("保持专注，完成今天的小目标", "Stay focused and finish today's goals"),

        // ==================== 主窗口：列表区 ====================
        ["AddTaskPlaceholder"] = ("添加任务，按 Enter 快速创建", "Add a task and press Enter"),
        ["TaskDetails"] = ("任务详情", "Task Details"),
        ["DeleteTask"] = ("删除任务", "Delete Task"),
        ["TipDeleteTask"] = ("删除当前任务（含其图片）", "Delete this task and its images"),
        ["Notes"] = ("笔记", "Notes"),
        ["NotesPlaceholder"] = ("添加备注、链接或者补充说明…", "Add notes, links, or details…"),
        ["SubTasks"] = ("子任务", "Subtasks"),
        ["GenerateFromNotes"] = ("从笔记生成", "From notes"),
        ["TipGenerateFromNotes"] = ("把笔记中的编号行、每行内容或分号分隔项转换成子任务", "Turn numbered lines, lines, or semicolon-separated items in notes into subtasks"),
        ["TipSubTaskPriority"] = ("设置子任务优先级", "Set subtask priority"),
        ["TipDeleteSubTask"] = ("删除子任务", "Delete subtask"),
        ["AddSubTaskPlaceholder"] = ("添加子任务，按 Enter 保存", "Add a subtask and press Enter"),
        ["Add"] = ("添加", "Add"),
        ["SubTasksHint"] = ("子任务可以单独勾选；全部完成后会提示是否同步完成主任务。", "Subtasks can be checked individually; when all are done, you'll be asked whether to complete the main task."),
        ["RemindMe"] = ("提醒我", "Remind me"),
        ["PickDate"] = ("选择日期", "Pick date"),
        ["Tomorrow"] = ("明天", "Tomorrow"),
        ["NextWeek"] = ("下周", "Next week"),
        ["ClearDate"] = ("清除日期", "Clear date"),
        ["Priority"] = ("优先级", "Priority"),
        ["PriorityNone"] = ("无", "None"),
        ["PriorityLow"] = ("低", "Low"),
        ["PriorityMedium"] = ("中", "Medium"),
        ["PriorityHigh"] = ("高", "High"),
        ["ListLabel"] = ("所属清单", "List"),
        ["ImagesSection"] = ("图片附件", "Image Attachments"),
        ["ImagesPasteTip"] = ("点击图片区域后按 Ctrl+V 粘贴剪贴板图片", "Click the image area, then press Ctrl+V to paste an image"),
        ["PasteImage"] = ("粘贴图片", "Paste image"),
        ["TipPasteImage"] = ("从剪贴板粘贴图片（Ctrl+V）", "Paste image from clipboard (Ctrl+V)"),
        ["AddImage"] = ("添加图片", "Add image"),
        ["RemoveImage"] = ("移除图片", "Remove image"),
        ["ImagesHint"] = ("支持 JPG / PNG / BMP / GIF / TIFF；点击图片区域后按 Ctrl+V 直接粘贴，也支持拖拽或上传", "Supports JPG / PNG / BMP / GIF / TIFF. Click the image area and press Ctrl+V to paste, or drag and drop / upload."),
        ["LocalOnlyHint"] = ("数据仅保存在本机，修改会自动保存", "Data stays on this device and is saved automatically"),
        ["SelectTaskTitle"] = ("选择一个任务", "Select a task"),
        ["SelectTaskSub"] = ("点击左侧任务卡片，查看详情、设置提醒和添加图片", "Click a task card to view details, set reminders, and add images"),

        // ==================== 日历 / 图片预览 ====================
        ["PrevMonth"] = ("上个月", "Previous month"),
        ["NextMonth"] = ("下个月", "Next month"),
        ["WeekdayMon"] = ("一", "Mon"),
        ["WeekdayTue"] = ("二", "Tue"),
        ["WeekdayWed"] = ("三", "Wed"),
        ["WeekdayThu"] = ("四", "Thu"),
        ["WeekdayFri"] = ("五", "Fri"),
        ["WeekdaySat"] = ("六", "Sat"),
        ["WeekdaySun"] = ("日", "Sun"),
        ["TipPrevImage"] = ("上一张（←）", "Previous (←)"),
        ["TipNextImage"] = ("下一张（→）", "Next (→)"),
        ["TipClosePreview"] = ("关闭预览（Esc）", "Close preview (Esc)"),
        ["ClosePreview"] = ("关闭预览", "Close preview"),
        ["PreviewHintSingle"] = ("点击空白处或按 Esc 关闭", "Click outside or press Esc to close"),
        ["PreviewHintMulti"] = ("← → 切换 · 点击空白处或按 Esc 关闭", "← → to browse · Click outside or press Esc to close"),

        // ==================== 卡片快捷编辑 ====================
        ["TipSetDue"] = ("点击设置截止日期", "Click to set due date"),
        ["ChipAddDate"] = ("+ 日期", "+ Date"),
        ["TipSetPriority"] = ("点击设置优先级", "Click to set priority"),
        ["ChipAddPriority"] = ("+ 优先级", "+ Priority"),
        ["TipMoveList"] = ("点击移动到其他清单", "Click to move to another list"),
        ["TipViewImages"] = ("点击查看图片", "Click to view images"),
        ["TipEditSubTasks"] = ("查看并编辑子任务", "View and edit subtasks"),
        ["ViewTaskImages"] = ("查看任务图片", "View task images"),
        ["TipClickToSet"] = ("点击设置", "Click to set"),

        // ==================== 日期 / 时间文案 ====================
        ["MonthYearFormat"] = ("yyyy年M月", "MMMM yyyy"),
        ["MonthDayFormat"] = ("M月d日", "MMM d"),
        ["MonthDayWeekFormat"] = ("M月d日 dddd", "MMM d, dddd"),
        ["MonthDayTimeFormat"] = ("M月d日 HH:mm", "MMM d, HH:mm"),
        ["DayAfterTomorrow"] = ("后天", "In 2 days"),
        ["DueNotSet"] = ("未设置", "Not set"),
        ["CreatedAt"] = ("创建于 {0}", "Created {0}"),
        ["Uncategorized"] = ("未分类", "Uncategorized"),

        // ==================== 列表头部 / 空状态 ====================
        ["ListFallback"] = ("清单", "List"),
        ["HeaderSearch"] = ("搜索「{0}」· {1} 个结果", "Search \"{0}\" · {1} results"),
        ["HeaderToday"] = ("{0} · {1} 个待办", "{0} · {1} open tasks"),
        ["HeaderImportant"] = ("优先级「中」及以上 · {0} 个待办", "Priority medium or higher · {0} open tasks"),
        ["HeaderPlanned"] = ("有到期日的任务 · {0} 个待办", "Tasks with a due date · {0} open tasks"),
        ["HeaderAll"] = ("全部未完成 · {0} 个待办", "All open tasks · {0} open tasks"),
        ["HeaderCompleted"] = ("完成于最近 · 共 {0} 个", "Recently completed · {0} total"),
        ["EmptyNoMatchTitle"] = ("没有找到匹配的任务", "No matching tasks"),
        ["EmptyNoMatchSub"] = ("换个关键词试试，或者清空搜索框", "Try another keyword or clear the search"),
        ["EmptyNoCompletedTitle"] = ("还没有完成的任务", "Nothing completed yet"),
        ["EmptyNoCompletedSub"] = ("完成一个任务后，它会被归档到这里", "Completed tasks will be archived here"),
        ["EmptyTodayTitle"] = ("今天没有安排", "Nothing scheduled today"),
        ["EmptyTodaySub"] = ("享受一下空闲，或者在上方添加一个小目标", "Enjoy the free time, or add a small goal above"),
        ["EmptyNoTasksTitle"] = ("这里还没有任务", "No tasks here yet"),
        ["EmptyDefaultSub"] = ("在上方输入框中添加，或到「计划中」看看", "Add one in the box above, or check Planned"),

        // ==================== 子任务 / 清单操作 ====================
        ["PromptSubTasksDoneTitle"] = ("子任务已全部完成", "All subtasks completed"),
        ["PromptSubTasksDoneMsg"] = ("这个任务的 {0} 个子项都完成了，是否同时把主任务标记为完成？\n\n完成后会移入「已完成」。", "All {0} subtasks of this task are done. Mark the main task as completed as well?\n\nIt will move to Completed."),
        ["CompleteMainTask"] = ("完成主任务", "Complete task"),
        ["PromptSubTasksDoneSub"] = ("主任务不会自动勾选，确认后才完成。", "The main task won't be checked until you confirm."),
        ["NotNow"] = ("暂不完成", "Not now"),
        ["MainTaskCompletedToast"] = ("主任务已同步完成", "Main task marked as completed"),
        ["ExtractNoItemsToast"] = ("笔记中没有可拆分的子项；可以每行写一项，或用 1、2、3 编号", "No items found in notes; write one item per line or number them 1, 2, 3"),
        ["ExtractDupToast"] = ("这些子项已经在子任务里了", "These items are already in the subtasks"),
        ["ExtractTitle"] = ("从笔记生成子任务", "Create Subtasks from Notes"),
        ["ExtractMsg"] = ("识别到 {0} 条可拆分内容，将新增 {1} 个子任务；原笔记会完整保留，方便你对照和撤销。", "Found {0} item(s); {1} new subtask(s) will be added. Your notes will be kept as-is so you can review or undo."),
        ["ExtractConfirm"] = ("生成子任务", "Create Subtasks"),
        ["ExtractSub"] = ("支持编号、每行一项或分号分隔；原笔记不会被修改。", "Supports numbering, one item per line, or semicolons; notes are not changed."),
        ["ExtractDoneToast"] = ("已生成 {0} 个子任务，原笔记已保留", "Added {0} subtask(s); notes kept"),
        ["RenameList"] = ("重命名清单", "Rename List"),
        ["DeleteList"] = ("删除清单", "Delete List"),
        ["NewListTitle"] = ("新建清单", "New List"),
        ["NewListSub"] = ("给清单起一个名字，用来归类你的任务", "Name this list to group your tasks"),
        ["NewListPlaceholder"] = ("例如：工作、生活、购物", "e.g. Work, Life, Shopping"),
        ["RenameListTitle"] = ("重命名清单", "Rename List"),
        ["RenameListSub"] = ("输入新的清单名称", "Enter a new list name"),
        ["RenameListPlaceholder"] = ("清单名称", "List name"),
        ["DeleteListMsgWithTasks"] = ("清单「{0}」里还有 {1} 个任务。删除清单会连同这些任务一起删除，且无法恢复。", "The list \"{0}\" still has {1} task(s). Deleting the list will also delete those tasks permanently."),
        ["DeleteListMsgEmpty"] = ("确定要删除清单「{0}」吗？", "Delete the list \"{0}\"?"),
        ["DeleteListSub"] = ("删除后无法恢复", "This cannot be undone"),
        ["NewListMenu"] = ("新建清单…", "New list…"),
        ["DeleteTaskTitle"] = ("删除任务", "Delete Task"),
        ["DeleteTaskMsg"] = ("确定要删除任务「{0}」吗？", "Delete the task \"{0}\"?"),
        ["DeleteTaskSub"] = ("任务和它附带的图片会一并删除，且无法恢复", "The task and its images will be deleted permanently"),

        // ==================== 设置 / 语言 ====================
        ["SettingsTitle"] = ("设置", "Settings"),
        ["SettingsSubtitle"] = ("管理 Todo 的数据位置、界面语言与外观", "Manage Todo's data location, language, and appearance"),
        ["DataLocationTitle"] = ("数据存储位置", "Data Location"),
        ["DataLocationSub"] = ("任务、图片和日志都会保存在这个文件夹，便于备份或放到其他磁盘。", "Tasks, images, and logs are stored in this folder, making backup or moving to another drive easy."),
        ["CurrentFolder"] = ("当前文件夹", "Current folder"),
        ["ChangeFolder"] = ("更改文件夹…", "Change Folder…"),
        ["OpenFolder"] = ("打开文件夹", "Open Folder"),
        ["DataLocationHint"] = ("更改后会重启 Todo；空文件夹会复制现有数据，已有数据则直接加载。", "Todo restarts after the change; an empty folder receives a copy of your data, while existing data is loaded directly."),
        ["Done"] = ("完成", "Done"),
        ["SettingsVersion"] = ("Todo {0} · 本地存储", "Todo {0} · Local storage"),
        ["LanguageTitle"] = ("界面语言", "Language"),
        ["LanguageSub"] = ("选择 Todo 的界面显示语言。", "Choose the display language for Todo."),
        ["LanguageSystem"] = ("跟随系统", "Follow system"),
        ["LanguageZh"] = ("简体中文", "简体中文"),
        ["LanguageEn"] = ("English", "English"),
        ["LanguageRestartHint"] = ("切换后会立即应用新界面语言，无需重启。", "The new language is applied immediately — no restart needed."),

        // ==================== 设置 / 外观主题 ====================
        ["AppearanceTitle"] = ("外观主题", "Appearance"),
        ["AppearanceSub"] = ("选择界面主题，也可以用自定义图片铺满整个窗口作为背景。", "Choose a theme, or use your own image as the full-window background."),
        ["ThemeLight"] = ("浅色", "Light"),
        ["ThemeDark"] = ("深色", "Dark"),
        ["ThemeSystem"] = ("跟随系统", "Follow system"),
        ["ThemeChinaRed"] = ("中国红", "China Red"),
        ["ThemeImage"] = ("图片主题", "Image"),
        ["ThemePickImage"] = ("选择图片", "Choose Image"),
        ["ThemeChangeImage"] = ("更换图片", "Change Image"),
        ["ThemeImageMissing"] = ("图片文件不存在，已回退为浅色主题", "Image file not found; fell back to Light"),
        ["ThemeImageFailedTitle"] = ("无法使用这张图片", "Cannot Use This Image"),
        ["ThemeImageFailedMsg"] = ("图片读取失败，请选择 JPG、PNG、BMP、TIF 或 GIF 格式的图片。", "Could not read the image. Choose a JPG, PNG, BMP, TIF, or GIF file."),
        ["WallpaperCropTitle"] = ("选择图片显示区域", "Choose Image Area"),
        ["WallpaperCropSubtitle"] = ("拖动选区或四角，选择用于铺满窗口的图片区域。", "Drag the selection or its corners to choose the area that fills the window."),
        ["WallpaperCropApply"] = ("应用", "Apply"),
        ["ThemeImageApplied"] = ("主题已切换为图片主题", "Image theme applied"),
        ["PickDataFolderTitle"] = ("选择数据保存文件夹", "Choose Data Folder"),
        ["EnvOverrideHint"] = ("当前数据位置由环境变量 TODOAPP_DATA_DIR 指定，设置不可更改。", "The data location is set by the TODOAPP_DATA_DIR environment variable and cannot be changed here."),

        // ==================== 数据目录切换 ====================
        ["FolderUnusableTitle"] = ("无法使用这个文件夹", "Cannot Use This Folder"),
        ["InvalidPathMsg"] = ("路径格式不正确，请重新选择。", "The path is not valid. Please choose again."),
        ["AlreadyCurrentFolder"] = ("已经是当前数据文件夹", "This is already the current data folder"),
        ["CannotUseFolderTitle"] = ("不能使用这个文件夹", "Cannot Use This Folder"),
        ["NestedFolderMsg"] = ("请选择一个与当前数据文件夹互不包含的其他文件夹。", "Choose a folder that does not contain, and is not inside, the current data folder."),
        ["InvalidDataJsonMsg"] = ("该文件夹中的 data.json 不是有效的 Todo 数据。", "The data.json in this folder is not valid Todo data."),
        ["SwitchDataTitle"] = ("切换数据位置", "Switch Data Location"),
        ["SwitchDataMsg"] = ("该文件夹已有 Todo 数据：\n{0}\n\n切换后将加载其中的任务，当前文件夹的数据不会复制。", "This folder already contains Todo data:\n{0}\n\nTodo will load the tasks from it. Data in the current folder will not be copied."),
        ["SwitchAndRestart"] = ("切换并重启", "Switch and Restart"),
        ["SwitchDataSub"] = ("当前数据会保留在原位置。", "Your current data stays where it is."),
        ["ChangeDataTitle"] = ("更改数据位置", "Change Data Location"),
        ["ChangeDataMsg"] = ("将把当前任务和图片复制到：\n{0}\n\n复制完成后 Todo 会重启，原文件夹会保留。", "Current tasks and images will be copied to:\n{0}\n\nTodo will restart after copying. The original folder will be kept."),
        ["CopyAndRestart"] = ("复制并重启", "Copy and Restart"),
        ["ChangeDataSub"] = ("同名文件将被覆盖。", "Files with the same name will be overwritten."),
        ["ChangeDataFailedTitle"] = ("更改数据位置失败", "Failed to Change Data Location"),
        ["CopyDataFailedMsg"] = ("无法复制数据：{0}", "Could not copy data: {0}"),

        // ==================== Markdown 导入导出 ====================
        ["ExportMenu"] = ("导出为 Markdown…", "Export as Markdown…"),
        ["ImportMenu"] = ("导入 Markdown…", "Import Markdown…"),
        ["NothingToExportTitle"] = ("没有可导出的任务", "Nothing to Export"),
        ["NothingToExportMsg"] = ("先创建一些任务，再导出 Markdown。", "Create some tasks first, then export to Markdown."),
        ["ExportDialogTitle"] = ("导出为 Markdown", "Export as Markdown"),
        ["FilterMarkdownAll"] = ("Markdown 文件|*.md|所有文件|*.*", "Markdown files|*.md|All files|*.*"),
        ["FilterMarkdownImport"] = ("Markdown 文件|*.md;*.markdown|所有文件|*.*", "Markdown files|*.md;*.markdown|All files|*.*"),
        ["FilterImages"] = ("图片文件|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|所有文件|*.*", "Image files|*.jpg;*.jpeg;*.png;*.bmp;*.gif;*.tif;*.tiff|All files|*.*"),
        ["ExportAskTitle"] = ("导出 Markdown", "Export Markdown"),
        ["ExportAskMsg"] = ("图片会压缩到约 300 KB 以内并嵌入文档，单个 .md 文件即可查看。\n是否同时导出原图？", "Images are compressed to about 300 KB and embedded, so a single .md file is enough.\nExport the original images as well?"),
        ["ExportWithOriginals"] = ("同时导出原图", "Export Originals Too"),
        ["ExportAskSub"] = ("选择“仅导出文档”则只生成 Markdown；原图会保存到所选目录下的「文件名-原图」文件夹。", "Choose \"Document Only\" to generate just the Markdown; originals are saved to a \"filename-originals\" folder under the selected directory."),
        ["ExportDocOnly"] = ("仅导出文档", "Document Only"),
        ["PickOriginalsFolder"] = ("选择原图保存位置", "Choose Folder for Original Images"),
        ["ExportOriginalsFailedToast"] = ("Markdown 已导出，但原图保存失败", "Markdown exported, but saving original images failed"),
        ["ExportedTasks"] = ("已导出 {0} 个任务", "Exported {0} task(s)"),
        ["ExportedImagesPart"] = ("，{0} 张图片已嵌入", ", {0} image(s) embedded"),
        ["ExportedOriginalsPart"] = ("，原图 {0} 张已另存", ", {0} original(s) saved separately"),
        ["ExportedSkippedPart"] = ("，{0} 张读取失败", ", {0} image(s) failed to read"),
        ["ExportFailedToast"] = ("导出失败，请检查文件是否被占用", "Export failed. Check whether the file is in use."),
        ["ImportDialogTitle"] = ("导入 Markdown", "Import Markdown"),
        ["ReadFileFailedToast"] = ("读取文件失败，请确认文件格式", "Failed to read the file. Check its format."),
        ["NoTasksFoundTitle"] = ("没有找到任务", "No Tasks Found"),
        ["NoTasksFoundMsg"] = ("这个 Markdown 文件里没有识别到待办任务。\n支持的行格式：- [ ] 任务内容，二级标题会作为清单名。", "No tasks were recognized in this Markdown file.\nSupported line format: - [ ] Task title. Level-2 headings become list names."),
        ["ImportMsgSummary"] = ("将导入 {0} 个任务，涉及 {1} 个清单。", "Import {0} task(s) across {1} list(s)."),
        ["ImportMsgImages"] = ("\n将恢复 {0} 张图片。", "\n{0} image(s) will be restored."),
        ["ImportMsgSubTasks"] = ("\n将恢复 {0} 个子任务。", "\n{0} subtask(s) will be restored."),
        ["ImportMsgKeepExisting"] = ("\n现有任务不会被删除。", "\nExisting tasks will not be deleted."),
        ["ImportConfirm"] = ("导入", "Import"),
        ["ImportSub"] = ("重复导入同一文件会产生重复任务", "Importing the same file again creates duplicate tasks"),
        ["ImportedTasks"] = ("已导入 {0} 个任务", "Imported {0} task(s)"),
        ["ImportedImagesPart"] = ("，{0} 张图片", ", {0} image(s)"),
        ["PickImagesTitle"] = ("选择图片", "Choose Images"),
        ["SelectTaskFirstToast"] = ("请先在列表中选择一个任务", "Select a task in the list first"),
        ["AddedOneImageToast"] = ("已添加 1 张图片", "Added 1 image"),
        ["AddedImagesToast"] = ("已添加 {0} 张图片", "Added {0} images"),
        ["PastedOneImageToast"] = ("已从剪贴板粘贴 1 张图片", "Pasted 1 image from clipboard"),
        ["PasteAddedOneToast"] = ("已从剪贴板添加 1 张图片", "Added 1 image from clipboard"),
        ["PasteAddedImagesToast"] = ("已从剪贴板添加 {0} 张图片", "Added {0} images from clipboard"),
        ["ClipboardFailedToast"] = ("读取剪贴板失败，请重试", "Could not read the clipboard. Please try again."),
        ["NoClipboardImageToast"] = ("剪贴板里没有图片", "No image in the clipboard"),

        // ==================== 异常提示 ====================
        ["UnexpectedErrorTitle"] = ("出了点小问题", "A Small Problem Occurred"),
        ["UnexpectedErrorMsg"] = ("出现了一点问题：{0}\n\n应用会继续运行，详细信息已写入日志。", "Something went wrong: {0}\n\nThe app will keep running. Details were written to the log."),

        // ==================== 首次启动示例数据 ====================
        ["SeedWorkList"] = ("工作", "Work"),
        ["SeedLifeList"] = ("生活", "Life"),
        ["SeedTask1Title"] = ("欢迎使用 Todo，点开我看看详情", "Welcome to Todo — open me for details"),
        ["SeedTask1Notes"] = ("这是一款轻量的本地待办应用：\n· 左侧切换智能清单与自定义清单\n· 在详情里设置到期日、优先级\n· 图片可以直接拖进来", "A lightweight local to-do app:\n· Switch between smart lists and your lists on the left\n· Set due dates and priorities in the details\n· Drag images straight in"),
        ["SeedTask2Title"] = ("给任务添加一张图片", "Add an image to a task"),
        ["SeedTask2Notes"] = ("任务详情 → 图片附件 → 添加图片，或把图片文件拖拽到详情面板。", "Task details → Image Attachments → Add image, or drag an image file onto the details panel."),
        ["SeedTask3Title"] = ("规划明天的三件重要小事", "Plan three important things for tomorrow"),
        ["SeedTask4Title"] = ("创建第一个任务", "Create your first task"),

        // ==================== Markdown 文件内容 ====================
        ["MdTitle"] = ("Todo 待办", "Todo Tasks"),
        ["MdExportSummary"] = ("> 导出时间：{0}　共 {1} 个任务", "> Exported at {0} · {1} task(s)"),
        ["MdImageNote"] = ("> 图片已压缩后嵌入本文档（单张约 300 KB），单个 .md 文件即可查看；如需原图，请在导出时选择「同时导出原图」。", "> Images are compressed and embedded (about 300 KB each) so one .md file is enough. To keep originals, choose \"Export Originals Too\" when exporting."),
        ["MdEditNote"] = ("> 可直接编辑此文件，再通过「导入 Markdown」放回 Todo。", "> You can edit this file and import it back into Todo via \"Import Markdown\"."),
        ["MdDue"] = ("到期", "Due"),
        ["MdPriority"] = ("优先级", "Priority"),
        ["MdCreated"] = ("创建", "Created"),
        ["MdCompleted"] = ("完成", "Completed"),
        ["MdImageAlt"] = ("图片", "Image"),
        ["MdOriginalsSuffix"] = ("-原图", "-originals"),
        ["MdFallbackTaskName"] = ("任务", "task")
    };

    public static string SettingCode { get; private set; } = SystemCode;
    public static string CurrentCode { get; private set; } = ChineseCode;
    public static bool IsEnglish => CurrentCode == EnglishCode;
    public static CultureInfo Culture => CultureInfo.GetCultureInfo(CurrentCode);

    /// <summary>界面显示语言发生变化时触发（同一设置值重启系统语言不发生变化时不触发）。</summary>
    public static event EventHandler? LanguageChanged;

    /// <summary>
    /// 根据配置值初始化语言。传 null / 空 / "system" 时跟随系统 UI 语言：
    /// 系统为中文则简体中文，其余一律 English。
    /// </summary>
    public static void Initialize(string? settingCode)
    {
        SettingCode = NormalizeSetting(settingCode);
        CurrentCode = ResolveLanguage(SettingCode);
    }

    /// <summary>
    /// 运行时应用新的语言设置（不重启）。若实际显示语言变化，会刷新 XAML 文案绑定并触发 LanguageChanged。
    /// </summary>
    public static bool ApplySetting(string? settingCode)
    {
        var normalized = NormalizeSetting(settingCode);
        var resolved = ResolveLanguage(normalized);
        var languageChanged = !string.Equals(CurrentCode, resolved, StringComparison.OrdinalIgnoreCase);
        SettingCode = normalized;
        CurrentCode = resolved;

        if (!languageChanged) return false;

        LocalizationSource.Instance.NotifyLanguageChanged();
        LanguageChanged?.Invoke(null, EventArgs.Empty);
        return true;
    }

    public static string NormalizeSetting(string? code)
    {
        if (string.IsNullOrWhiteSpace(code)) return SystemCode;
        var value = code.Trim();
        if (value.Equals(EnglishCode, StringComparison.OrdinalIgnoreCase) ||
            value.Equals("en", StringComparison.OrdinalIgnoreCase))
            return EnglishCode;
        if (value.Equals(ChineseCode, StringComparison.OrdinalIgnoreCase) ||
            value.Equals("zh", StringComparison.OrdinalIgnoreCase))
            return ChineseCode;
        return SystemCode;
    }

    private static string ResolveLanguage(string settingCode)
    {
        if (settingCode == EnglishCode) return EnglishCode;
        if (settingCode == ChineseCode) return ChineseCode;

        var ui = CultureInfo.CurrentUICulture;
        if (ui.TwoLetterISOLanguageName.Equals("zh", StringComparison.OrdinalIgnoreCase))
            return ChineseCode;

        // 某些系统只有中性区域设置时的兜底
        var name = ui.Name;
        return name.StartsWith("zh", StringComparison.OrdinalIgnoreCase) ? ChineseCode : EnglishCode;
    }

    public static string T(string key)
    {
        if (Entries.TryGetValue(key, out var entry))
            return IsEnglish ? entry.En : entry.Zh;
        return key;
    }

    /// <summary>获取指定语言的文案，用于识别并翻译内置示例数据。</summary>
    public static string ForLanguage(string key, bool english)
    {
        if (Entries.TryGetValue(key, out var entry))
            return english ? entry.En : entry.Zh;
        return key;
    }

    public static string F(string key, params object[] args)
        => string.Format(Culture, T(key), args);

    public static string PriorityName(int priority) => priority switch
    {
        3 => T("PriorityHigh"),
        2 => T("PriorityMedium"),
        1 => T("PriorityLow"),
        _ => T("PriorityNone")
    };

    public static string OverdueText(int days)
    {
        if (IsEnglish)
            return days == 1 ? "Overdue 1 day" : $"Overdue {days} days";
        return $"逾期 {days} 天";
    }

    public static string FormatDate(DateTime date, string formatKey)
        => date.ToString(T(formatKey), Culture);
}

/// <summary>
/// XAML 中使用的本地化标记扩展：Text="{loc:Loc Today}"。
/// 返回绑定到 LocalizationSource 索引器的 Binding，语言切换时会自动刷新。
/// </summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension : MarkupExtension
{
    public LocExtension()
    {
    }

    public LocExtension(string key)
    {
        Key = key;
    }

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        if (string.IsNullOrEmpty(Key)) return string.Empty;

        var binding = new Binding($"[{Key}]")
        {
            Source = LocalizationSource.Instance,
            Mode = BindingMode.OneWay
        };
        return binding.ProvideValue(serviceProvider);
    }
}

/// <summary>供 XAML 绑定使用的本地化数据源，语言变更时通知所有索引器绑定刷新。</summary>
public sealed class LocalizationSource : INotifyPropertyChanged
{
    public static LocalizationSource Instance { get; } = new();

    private LocalizationSource()
    {
    }

    public string this[string key] => Localization.T(key);

    public event PropertyChangedEventHandler? PropertyChanged;

    internal void NotifyLanguageChanged()
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
}