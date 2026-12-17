using System.Collections.ObjectModel;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;
using TodoApp.Converters;
using TodoApp.Dialogs;
using TodoApp.Models;
using TodoApp.Services;
using static TodoApp.Services.Localization;
using Shapes = System.Windows.Shapes;

namespace TodoApp;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private enum ViewFilter { Today, Important, Planned, All, Completed, List }

    private const string IconPencil = "M2.2,13.8 L2.9,10.6 L10.6,2.9 L13.1,5.4 L5.4,13.1 Z M9.3,4.2 L11.8,6.7";
    private const string IconTrash = "M2.5,4.2 H13.5 M6,4.2 V2.6 H10 V4.2 M4.1,4.2 L4.9,13.6 H11.1 L11.9,4.2 M6.6,6.6 V11.4 M9.4,6.6 V11.4";
    private const string IconPlus = "M8,3 V13 M3,8 H13";
    private const string IconCheck = "M3,8.5 L6.5,12 L12.5,4.5";
    private const string IconExport = "M8,10.2 V2 M4.7,5.3 L8,2 L11.3,5.3 M2.8,13.4 H13.2";
    private const string IconImport = "M8,2 V10.2 M4.7,6.9 L8,10.2 L11.3,6.9 M2.8,13.4 H13.2";

    private static readonly Regex NoteNumberedLine = new(
        @"^\s*(?:\d{1,3}\s*[、.．)]|[一二三四五六七八九十]{1,3}\s*[、.．)]|[(（]\d{1,3}[)）])\s*(?<text>.+?)\s*$",
        RegexOptions.Compiled);

    private static readonly Regex NoteItemPrefix = new(
        @"^(?:(?:[-*•·▪□☐]|\[[ xX]\])\s*)+",
        RegexOptions.Compiled);

    public event PropertyChangedEventHandler? PropertyChanged;

    public ObservableCollection<TodoItem> ActiveTasks { get; } = new();
    public ObservableCollection<TodoItem> DoneTasks { get; } = new();

    private ViewFilter _filter = ViewFilter.Today;
    private Guid? _listId;
    private TodoItem? _current;
    private TodoItem? _calendarTask;
    private TodoItem? _listPickerTask;
    private string _search = string.Empty;
    private bool _suppressFilter;
    private bool _suppressPriority;
    private readonly DispatcherTimer _saveTimer;
    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.2) };
    private DateTime _calMonth = new(DateTime.Today.Year, DateTime.Today.Month, 1);
    private List<string> _previewImages = new();
    private int _previewIndex;
    private readonly Dictionary<Guid, bool> _subTaskAllCompleteState = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        var workArea = SystemParameters.WorkArea;
        Width = Math.Max(MinWidth, Math.Min(Width, workArea.Width - 48));
        Height = Math.Max(MinHeight, Math.Min(Height, workArea.Height - 48));

        ActiveTasksControl.ItemsSource = ActiveTasks;
        DoneTasksControl.ItemsSource = DoneTasks;
        ListsBox.ItemsSource = AppStore.Lists;

        _saveTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        _saveTimer.Tick += (_, _) =>
        {
            _saveTimer.Stop();
            Persist();
        };

        _toastTimer.Tick += (_, _) =>
        {
            _toastTimer.Stop();
            var fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(260));
            fade.Completed += (_, _) => ToastHost.Visibility = Visibility.Collapsed;
            ToastHost.BeginAnimation(OpacityProperty, fade);
        };

        foreach (var task in AppStore.Tasks) Attach(task);

        Loaded += (_, _) =>
        {
            NavToday.IsChecked = true;
            if (_current == null && ActiveTasks.Count > 0)
                SelectTask(ActiveTasks[0]);
            AddBox.Focus();
            UpdateSaveHint();
        };

        StateChanged += (_, _) => SyncWindowState();
        SourceInitialized += (_, _) =>
        {
            if (PresentationSource.FromVisual(this) is HwndSource source)
                source.AddHook(WndProc);
        };
        TodoApp.Services.Localization.LanguageChanged += OnLanguageChanged;
        ThemeManager.ThemeChanged += OnThemeChanged;
        Closed += (_, _) =>
        {
            TodoApp.Services.Localization.LanguageChanged -= OnLanguageChanged;
            ThemeManager.ThemeChanged -= OnThemeChanged;
        };
        ApplyThemeVisuals(false);
        SyncWindowState();
    }

    private void OnLanguageChanged(object? sender, EventArgs e) => RefreshLanguage();

    private void OnThemeChanged(object? sender, EventArgs e) => ApplyThemeVisuals(true);

    private void ApplyThemeVisuals(bool refreshContent)
    {
        var wallpaper = ThemeManager.IsImageTheme ? ThemeManager.WallpaperImage : null;
        ThemeWallpaper.Source = wallpaper;
        ThemeWallpaper.Visibility = wallpaper != null ? Visibility.Visible : Visibility.Collapsed;
        ThemeVeil.Visibility = wallpaper != null ? Visibility.Visible : Visibility.Collapsed;

        if (!refreshContent) return;

        foreach (var task in AppStore.Tasks)
        {
            Hydrate(task);
            task.RefreshLocalizedBindings();
        }

        UpdateCounts();
        UpdateHeader();
        UpdateEmptyState();
        UpdateDoneSection();
        UpdateSaveHint();

        if (CalendarPopup.IsOpen) BuildCalendar(_calMonth);
        if (PreviewLayer.Visibility == Visibility.Visible) RenderPreview();
    }

    private void RefreshLanguage()
    {
        // 更新依赖当前语言的代码文本与任务绑定，不重建窗口、不重置滚动位置。
        // 内置示例任务 / 清单若仍保持初始内容，也跟随界面语言切换。
        if (AppStore.RefreshSampleTexts()) AppStore.Save();

        foreach (var task in AppStore.Tasks)
        {
            Hydrate(task);
            task.RefreshLocalizedBindings();
        }

        UpdateCounts();
        UpdateHeader();
        UpdateEmptyState();
        UpdateDoneSection();
        UpdateSaveHint();

        if (CalendarPopup.IsOpen) BuildCalendar(_calMonth);
        if (PreviewLayer.Visibility == Visibility.Visible) RenderPreview();
    }

    // 无边框窗口最大化时按显示器工作区（去掉任务栏）处理，避免底部被任务栏遮挡。
    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMinMaxInfo
    {
        public NativePoint Reserved;
        public NativePoint MaxSize;
        public NativePoint MaxPosition;
        public NativePoint MinTrackSize;
        public NativePoint MaxTrackSize;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left; public int Top; public int Right; public int Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeMonitorInfo
    {
        public int Size;
        public NativeRect Monitor;
        public NativeRect Work;
        public uint Flags;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint flags);

    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    private static extern bool GetMonitorInfo(IntPtr monitor, ref NativeMonitorInfo info);

    private static IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        const int WM_GETMINMAXINFO = 0x0024;
        const uint MONITOR_DEFAULTTONEAREST = 2;

        if (msg == WM_GETMINMAXINFO && lParam != IntPtr.Zero)
        {
            var monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero)
            {
                var info = new NativeMonitorInfo { Size = Marshal.SizeOf<NativeMonitorInfo>() };
                if (GetMonitorInfo(monitor, ref info))
                {
                    var mmi = Marshal.PtrToStructure<NativeMinMaxInfo>(lParam);
                    mmi.MaxPosition.X = info.Work.Left - info.Monitor.Left;
                    mmi.MaxPosition.Y = info.Work.Top - info.Monitor.Top;
                    mmi.MaxSize.X = info.Work.Right - info.Work.Left;
                    mmi.MaxSize.Y = info.Work.Bottom - info.Work.Top;
                    Marshal.StructureToPtr(mmi, lParam, true);
                    handled = true;
                }
            }
        }

        return IntPtr.Zero;
    }

    // ==================== 数据上下文属性 ====================

    public int TodayCount => AppStore.Tasks.Count(t => !t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value.Date <= DateTime.Today);
    public int ImportantCount => AppStore.Tasks.Count(t => !t.IsCompleted && t.Priority >= 2);
    public int PlannedCount => AppStore.Tasks.Count(t => !t.IsCompleted && t.DueDate.HasValue);
    public int AllCount => AppStore.Tasks.Count(t => !t.IsCompleted);
    public int CompletedCount => AppStore.Tasks.Count(t => t.IsCompleted);
    public int DoneCount => DoneTasks.Count;

    public string TodayProgressText => $"{TodayDone}/{TodayTotal}";
    public double TodayProgressPercent => TodayTotal == 0 ? 0 : Math.Round(TodayDone * 100.0 / TodayTotal, 0);

    private int TodayTotal => AppStore.Tasks.Count(t => t.DueDate.HasValue && t.DueDate.Value.Date == DateTime.Today);
    private int TodayDone => AppStore.Tasks.Count(t => t.IsCompleted && t.DueDate.HasValue && t.DueDate.Value.Date == DateTime.Today);

    // ==================== 核心刷新 ====================

    private void Rebuild()
    {
        var search = _search.Trim();

        bool Match(TodoItem t)
        {
            if (search.Length == 0) return true;
            return (t.Title?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false)
                   || (t.Notes?.Contains(search, StringComparison.OrdinalIgnoreCase) ?? false);
        }

        IEnumerable<TodoItem> source = AppStore.Tasks.Where(Match);

        if (search.Length == 0)
        {
            source = _filter switch
            {
                ViewFilter.Today => source.Where(t => t.DueDate.HasValue && t.DueDate.Value.Date <= DateTime.Today),
                ViewFilter.Important => source.Where(t => t.Priority >= 2),
                ViewFilter.Planned => source.Where(t => t.DueDate.HasValue),
                ViewFilter.List => source.Where(t => t.ListId == _listId),
                _ => source
            };
        }

        var all = source.ToList();

        foreach (var task in AppStore.Tasks) Hydrate(task);

        if (_filter == ViewFilter.Completed)
        {
            Fill(ActiveTasks, all.Where(t => t.IsCompleted)
                .OrderByDescending(t => t.CompletedAt ?? t.CreatedAt));
            DoneTasks.Clear();
        }
        else
        {
            Fill(ActiveTasks, OrderTasks(all.Where(t => !t.IsCompleted)));
            Fill(DoneTasks, all.Where(t => t.IsCompleted)
                .OrderByDescending(t => t.CompletedAt ?? t.CreatedAt));
        }

        if (_current != null && !ActiveTasks.Contains(_current) && !DoneTasks.Contains(_current))
            SelectTask(null);

        foreach (var task in AppStore.Tasks)
            task.IsSelected = ReferenceEquals(task, _current);

        UpdateCounts();
        UpdateHeader();
        UpdateEmptyState();
        UpdateDoneSection();
    }

    private static IEnumerable<TodoItem> OrderTasks(IEnumerable<TodoItem> source)
        => source.OrderBy(t => t.DueDate.HasValue ? 0 : 1)
                 .ThenBy(t => t.DueDate ?? DateTime.MaxValue)
                 .ThenByDescending(t => t.Priority)
                 .ThenByDescending(t => t.CreatedAt);

    private static void Fill(ObservableCollection<TodoItem> target, IEnumerable<TodoItem> items)
    {
        target.Clear();
        foreach (var item in items) target.Add(item);
    }

    private void Hydrate(TodoItem task)
    {
        var list = AppStore.Lists.FirstOrDefault(l => l.Id == task.ListId);
        task.ListName = list?.Name ?? T("Uncategorized");
        task.ListColor = list?.Color ?? "#5B7CFA";
        task.ShowListBadge = _filter != ViewFilter.List;
    }

    private void UpdateCounts()
    {
        foreach (var list in AppStore.Lists)
            list.Count = AppStore.Tasks.Count(t => t.ListId == list.Id && !t.IsCompleted);

        OnPropertyChanged(nameof(TodayCount));
        OnPropertyChanged(nameof(ImportantCount));
        OnPropertyChanged(nameof(PlannedCount));
        OnPropertyChanged(nameof(AllCount));
        OnPropertyChanged(nameof(CompletedCount));
        OnPropertyChanged(nameof(DoneCount));
        OnPropertyChanged(nameof(TodayProgressText));
        OnPropertyChanged(nameof(TodayProgressPercent));
    }

    private void UpdateHeader()
    {
        var list = _listId.HasValue ? AppStore.Lists.FirstOrDefault(l => l.Id == _listId) : null;
        var today = FormatDate(DateTime.Today, "MonthDayWeekFormat");
        var keyword = _search.Trim();

        HeaderTitle.Text = _filter switch
        {
            ViewFilter.Today => T("Today"),
            ViewFilter.Important => T("Important"),
            ViewFilter.Planned => T("Planned"),
            ViewFilter.All => T("AllTasks"),
            ViewFilter.Completed => T("Completed"),
            _ => list?.Name ?? T("ListFallback")
        };

        if (keyword.Length > 0)
        {
            HeaderSub.Text = F("HeaderSearch", keyword, ActiveTasks.Count + DoneTasks.Count);
            return;
        }

        HeaderSub.Text = _filter switch
        {
            ViewFilter.Today => F("HeaderToday", today, ActiveTasks.Count),
            ViewFilter.Important => F("HeaderImportant", ActiveTasks.Count),
            ViewFilter.Planned => F("HeaderPlanned", ActiveTasks.Count),
            ViewFilter.All => F("HeaderAll", ActiveTasks.Count),
            ViewFilter.Completed => F("HeaderCompleted", ActiveTasks.Count),
            _ => F("HeaderToday", today, ActiveTasks.Count)
        };
    }

    private void UpdateEmptyState()
    {
        var empty = ActiveTasks.Count == 0 && DoneTasks.Count == 0;
        EmptyPanel.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        if (!empty) return;

        if (_search.Trim().Length > 0)
        {
            EmptyTitle.Text = T("EmptyNoMatchTitle");
            EmptySub.Text = T("EmptyNoMatchSub");
        }
        else if (_filter == ViewFilter.Completed)
        {
            EmptyTitle.Text = T("EmptyNoCompletedTitle");
            EmptySub.Text = T("EmptyNoCompletedSub");
        }
        else if (_filter == ViewFilter.Today)
        {
            EmptyTitle.Text = T("EmptyTodayTitle");
            EmptySub.Text = T("EmptyTodaySub");
        }
        else
        {
            EmptyTitle.Text = T("EmptyNoTasksTitle");
            EmptySub.Text = T("EmptyDefaultSub");
        }
    }

    private void UpdateDoneSection()
    {
        var visible = _filter != ViewFilter.Completed && DoneTasks.Count > 0;
        DoneToggle.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        if (!visible)
        {
            DoneTasksControl.Visibility = Visibility.Collapsed;
            return;
        }
        DoneTasksControl.Visibility = DoneToggle.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
    }

    private void DoneToggle_Changed(object sender, RoutedEventArgs e) => UpdateDoneSection();

    // ==================== 选择 / 详情 ====================

    private void SelectTask(TodoItem? task)
    {
        _current = task;

        foreach (var item in AppStore.Tasks)
            item.IsSelected = ReferenceEquals(item, task);

        if (task == null)
        {
            DetailHeader.Visibility = Visibility.Collapsed;
            DetailScroll.DataContext = null;
            DetailScroll.Visibility = Visibility.Collapsed;
            DetailEmpty.Visibility = Visibility.Visible;
            return;
        }

        DetailHeader.Visibility = Visibility.Visible;
        DetailScroll.DataContext = task;
        DetailScroll.Visibility = Visibility.Visible;
        DetailEmpty.Visibility = Visibility.Collapsed;
        SubTaskInput.Text = string.Empty;
        SyncDetailState();
        DetailScroll.ScrollToTop();
    }

    private void SyncDetailState()
    {
        var task = _current;
        if (task == null) return;

        _suppressPriority = true;
        Pri0.IsChecked = task.Priority == 0;
        Pri1.IsChecked = task.Priority == 1;
        Pri2.IsChecked = task.Priority == 2;
        Pri3.IsChecked = task.Priority == 3;
        _suppressPriority = false;
    }

    private void TaskCard_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement element && element.DataContext is TodoItem task)
        {
            SelectTask(task);
            e.Handled = true;
        }
    }

    private void CardDue_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: TodoItem task } button)
        {
            OpenCalendarFor(task, button);
            e.Handled = true;
        }
    }

    private void CardPriority_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: TodoItem task } button)
        {
            OpenPriorityPicker(task.Priority, priority => task.Priority = priority, button);
            e.Handled = true;
        }
    }

    private void CardList_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: TodoItem task } button)
        {
            OpenListPicker(task, button);
            e.Handled = true;
        }
    }

    private void CardImages_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TodoItem task } && task.Images.Count > 0)
        {
            OpenPreview(task, 0);
            e.Handled = true;
        }
    }

    private void CardSubTasks_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TodoItem task })
        {
            SelectTask(task);
            Dispatcher.BeginInvoke(new Action(() => SubTasksSection.BringIntoView()),
                DispatcherPriority.Background);
            e.Handled = true;
        }
    }

    // ==================== 任务新增 / 编辑 ====================

    private void AddBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        AddTask();
        e.Handled = true;
    }

    private void AddTask()
    {
        var title = AddBox.Text.Trim();
        if (title.Length == 0) return;

        if (_filter == ViewFilter.Completed)
        {
            _suppressFilter = true;
            NavAll.IsChecked = true;
            _suppressFilter = false;
            _filter = ViewFilter.All;
            _listId = null;
        }

        var list = (_filter == ViewFilter.List && _listId.HasValue
                       ? AppStore.Lists.FirstOrDefault(l => l.Id == _listId)
                       : null)
                   ?? AppStore.Lists.FirstOrDefault();

        var task = new TodoItem
        {
            Title = title,
            ListId = list?.Id ?? Guid.NewGuid(),
            CreatedAt = DateTime.Now
        };

        if (_filter == ViewFilter.Today) task.DueDate = DateTime.Today;
        if (_filter == ViewFilter.Planned) task.DueDate = DateTime.Today.AddDays(1);
        if (_filter == ViewFilter.Important) task.Priority = 3;

        Attach(task);
        AppStore.Tasks.Add(task);
        AddBox.Clear();
        _current = task;
        Persist();
        Rebuild();
        SelectTask(task);
        AddBox.Focus();
    }

    private void Attach(TodoItem task)
    {
        task.EnsureSubscribed();
        task.PropertyChanged -= Task_PropertyChanged;
        task.PropertyChanged += Task_PropertyChanged;
        _subTaskAllCompleteState[task.Id] = AllSubTasksComplete(task);
    }

    private void Task_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not TodoItem task) return;

        switch (e.PropertyName)
        {
            case nameof(TodoItem.IsCompleted):
                task.CompletedAt = task.IsCompleted ? DateTime.Now : null;
                SyncSubTasksCompletion(task);
                Persist();
                Rebuild();
                break;

            case nameof(TodoItem.Title):
            case nameof(TodoItem.Notes):
                _saveTimer.Stop();
                _saveTimer.Start();
                break;

            case nameof(TodoItem.SubTaskProgressText):
                var wasAllComplete = _subTaskAllCompleteState.TryGetValue(task.Id, out var previousAll) && previousAll;
                var isAllComplete = AllSubTasksComplete(task);
                _subTaskAllCompleteState[task.Id] = isAllComplete;

                if (isAllComplete && !wasAllComplete && !task.IsCompleted && ReferenceEquals(task, _current))
                {
                    Dispatcher.BeginInvoke(new Action(() => PromptCompleteMainTask(task)),
                        DispatcherPriority.Background);
                }

                _saveTimer.Stop();
                _saveTimer.Start();
                break;

            case nameof(TodoItem.DueDate):
            case nameof(TodoItem.Priority):
            case nameof(TodoItem.ListId):
                if (e.PropertyName == nameof(TodoItem.Priority) && ReferenceEquals(task, _current))
                    SyncDetailState();
                Persist();
                Rebuild();
                break;
        }
    }

    private static bool AllSubTasksComplete(TodoItem task)
        => task.SubTaskTotal > 0 && task.SubTaskDoneCount == task.SubTaskTotal;

    /// <summary>
    /// 主任务勾选/取消完成时，子任务跟随同步，避免完成的主任务下面还挂着未完成的子项。
    /// </summary>
    private void SyncSubTasksCompletion(TodoItem task)
    {
        if (task.SubTasks.Count == 0) return;

        var target = task.IsCompleted;
        var changed = false;
        foreach (var subTask in task.SubTasks)
        {
            if (subTask.IsCompleted == target) continue;
            subTask.IsCompleted = target;
            changed = true;
        }

        if (changed) _subTaskAllCompleteState[task.Id] = AllSubTasksComplete(task);
    }

    private void PromptCompleteMainTask(TodoItem task)
    {
        if (!IsVisible || task.IsCompleted || !AllSubTasksComplete(task) || !ReferenceEquals(task, _current))
            return;

        if (!ConfirmDialog.Ask(this, T("PromptSubTasksDoneTitle"),
                F("PromptSubTasksDoneMsg", task.SubTaskTotal),
                T("CompleteMainTask"), false,
                T("PromptSubTasksDoneSub"), T("NotNow"))) return;

        task.IsCompleted = true;
        ShowToast(T("MainTaskCompletedToast"));
    }

    // ==================== 子任务 ====================

    private void AddSubTask_Click(object sender, RoutedEventArgs e) => AddSubTaskFromInput();

    private void SubTaskInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        AddSubTaskFromInput();
        e.Handled = true;
    }

    private void AddSubTaskFromInput()
    {
        if (_current == null) return;

        var title = SubTaskInput.Text.Trim();
        if (title.Length == 0) return;

        _current.SubTasks.Add(new SubTask { Title = title });
        SubTaskInput.Clear();
        Persist();
    }

    private void SubTaskDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null || sender is not FrameworkElement { DataContext: SubTask subTask }) return;

        _current.SubTasks.Remove(subTask);
        Persist();
    }

    private void SubTaskPriority_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SubTask subTask } button)
        {
            OpenPriorityPicker(subTask.Priority, priority => subTask.Priority = priority, button);
            e.Handled = true;
        }
    }

    private void ExtractSubTasks_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;

        var items = ParseNoteSubTasks(_current.Notes);
        if (items.Count == 0)
        {
            ShowToast(T("ExtractNoItemsToast"), false);
            return;
        }

        var existing = new HashSet<string>(
            _current.SubTasks.Select(t => t.Title.Trim()), StringComparer.OrdinalIgnoreCase);
        var additions = items.Where(t => !existing.Contains(t)).ToList();
        if (additions.Count == 0)
        {
            ShowToast(T("ExtractDupToast"), false);
            return;
        }

        if (!ConfirmDialog.Ask(this, T("ExtractTitle"),
                F("ExtractMsg", items.Count, additions.Count),
                T("ExtractConfirm"), false,
                T("ExtractSub"))) return;

        foreach (var item in additions)
            _current.SubTasks.Add(new SubTask { Title = item });

        Persist();
        ShowToast(F("ExtractDoneToast", additions.Count));
    }

    private static List<string> ParseNoteSubTasks(string notes)
    {
        var result = new List<string>();
        if (string.IsNullOrWhiteSpace(notes)) return result;

        var numbered = new List<string>();
        var plain = new List<string>();

        foreach (var rawLine in notes.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            var line = NoteItemPrefix.Replace(rawLine.Trim(), "").Trim();
            if (line.Length == 0 || IsNoteHeading(line)) continue;

            var match = NoteNumberedLine.Match(line);
            if (match.Success)
            {
                var text = CleanNoteItem(match.Groups["text"].Value);
                if (text.Length > 0 && !IsNoteHeading(text)) numbered.Add(text);
            }
            else
            {
                plain.Add(line);
            }
        }

        var chosen = numbered.Count > 0 ? numbered : plain;

        // 只有一整段时，允许用中文/英文分号拆成多个子项。
        if (chosen.Count == 1)
        {
            var segments = chosen[0]
                .Split(new[] { '；', ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(s => CleanNoteItem(s))
                .Where(s => s.Length > 0 && !IsNoteHeading(s))
                .ToList();

            if (segments.Count > 1) chosen = segments;
        }

        foreach (var item in chosen)
        {
            var text = CleanNoteItem(item);
            if (text.Length > 0 && !result.Contains(text, StringComparer.OrdinalIgnoreCase))
                result.Add(text);
        }

        return result;
    }

    private static string CleanNoteItem(string text)
        => NoteItemPrefix.Replace(text.Trim(), "").Trim();

    private static bool IsNoteHeading(string text)
    {
        var value = text.Trim();
        if (value.Length == 0) return true;
        if (value.EndsWith("：") || value.EndsWith(":")) return true;
        if (value.StartsWith("#", StringComparison.Ordinal)) return true;
        return value.Length >= 3 && value.All(c => c is '-' or '*' or '=' or '_' or ' ');
    }


    // ==================== 侧边栏筛选 ====================

    private void Filter_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressFilter) return;
        if (sender is not RadioButton radio || radio.IsChecked != true) return;

        _filter = radio.Tag?.ToString() switch
        {
            "important" => ViewFilter.Important,
            "planned" => ViewFilter.Planned,
            "all" => ViewFilter.All,
            "completed" => ViewFilter.Completed,
            _ => ViewFilter.Today
        };
        _listId = null;

        _suppressFilter = true;
        ListsBox.SelectedItem = null;
        _suppressFilter = false;

        Rebuild();
    }

    private void ListsBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressFilter) return;
        if (ListsBox.SelectedItem is not TodoList list) return;

        _filter = ViewFilter.List;
        _listId = list.Id;

        _suppressFilter = true;
        NavToday.IsChecked = false;
        NavImportant.IsChecked = false;
        NavPlanned.IsChecked = false;
        NavAll.IsChecked = false;
        NavCompleted.IsChecked = false;
        _suppressFilter = false;

        Rebuild();
    }

    private void ListsBox_PreviewMouseRightButtonUp(object sender, MouseButtonEventArgs e)
    {
        var element = e.OriginalSource as DependencyObject;
        while (element is not null and not ListBoxItem) element = VisualTreeHelper.GetParent(element);
        if (element is ListBoxItem { DataContext: TodoList list } item)
        {
            item.IsSelected = true;
            OpenListContext(list);
            e.Handled = true;
        }
    }

    private void OpenListContext(TodoList list)
    {
        ListContextPanel.Children.Clear();
        ListContextPanel.Children.Add(CreateMenuButton(T("RenameList"), IconPencil, false, () =>
        {
            ListContextPopup.IsOpen = false;
            RenameList(list);
        }));
        ListContextPanel.Children.Add(CreateMenuButton(T("DeleteList"), IconTrash, true, () =>
        {
            ListContextPopup.IsOpen = false;
            DeleteList(list);
        }));

        ListContextPopup.PlacementTarget = null;
        ListContextPopup.Placement = PlacementMode.MousePoint;
        ListContextPopup.IsOpen = true;
    }

    private void AddList_Click(object sender, RoutedEventArgs e) => AddList(false);

    private void AddList(bool assignToCurrent)
    {
        var dialog = new InputDialog(T("NewListTitle"), T("NewListSub"), T("NewListPlaceholder")) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        var palette = new[] { "#5B7CFA", "#22B8A6", "#F59E0B", "#E5484D", "#8B5CF6", "#EC4899", "#0EA5E9" };
        var list = new TodoList
        {
            Name = dialog.Value,
            Color = palette[AppStore.Lists.Count % palette.Length]
        };

        AppStore.Lists.Add(list);
        var target = _listPickerTask ?? _current;
        if (assignToCurrent && target != null) target.ListId = list.Id;

        SelectList(list);
    }

    private void SelectList(TodoList list)
    {
        Persist();

        _suppressFilter = true;
        NavToday.IsChecked = false;
        NavImportant.IsChecked = false;
        NavPlanned.IsChecked = false;
        NavAll.IsChecked = false;
        NavCompleted.IsChecked = false;
        _suppressFilter = false;

        _filter = ViewFilter.List;
        _listId = list.Id;
        ListsBox.SelectedItem = list;
        Rebuild();
    }

    private void RenameList(TodoList list)
    {
        var dialog = new InputDialog(T("RenameListTitle"), T("RenameListSub"), T("RenameListPlaceholder"), list.Name) { Owner = this };
        if (dialog.ShowDialog() != true) return;

        list.Name = dialog.Value;
        Persist();
        Rebuild();
    }

    private void DeleteList(TodoList list)
    {
        var count = AppStore.Tasks.Count(t => t.ListId == list.Id);
        var message = count > 0
            ? F("DeleteListMsgWithTasks", list.Name, count)
            : F("DeleteListMsgEmpty", list.Name);
        if (!ConfirmDialog.Ask(this, T("DeleteList"), message, T("DeleteList"), true, T("DeleteListSub"))) return;

        foreach (var task in AppStore.Tasks.Where(t => t.ListId == list.Id).ToList())
            RemoveTaskInternal(task);

        AppStore.Lists.Remove(list);

        if (_listId == list.Id)
        {
            _listId = null;
            _filter = ViewFilter.All;
            _suppressFilter = true;
            NavAll.IsChecked = true;
            _suppressFilter = false;
        }

        Persist();
        Rebuild();
    }

    // ==================== 详情编辑 ====================

    private void PickDate_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        OpenCalendarFor(_current, PickDateBtn);
    }

    private void OpenCalendarFor(TodoItem task, FrameworkElement anchor)
    {
        _calendarTask = task;
        CalendarPopup.IsOpen = false;
        BuildCalendar(task.DueDate ?? DateTime.Today);
        CalendarPopup.PlacementTarget = anchor;
        PlacePopupAdaptive(CalendarPopup, anchor, 296);
        CalendarPopup.IsOpen = true;
    }

    private void QuickDate_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null || sender is not Button button) return;

        CalendarPopup.IsOpen = false;
        ApplyQuickDate(_current, button.Tag?.ToString());
    }

    private void CalendarQuickDate_Click(object sender, RoutedEventArgs e)
    {
        if (_calendarTask == null || sender is not Button button) return;

        var task = _calendarTask;
        CalendarPopup.IsOpen = false;
        ApplyQuickDate(task, button.Tag?.ToString());
    }

    private static void ApplyQuickDate(TodoItem task, string? tag)
    {
        if (tag == "-1")
        {
            task.DueDate = null;
        }
        else if (int.TryParse(tag, out var days))
        {
            task.DueDate = DateTime.Today.AddDays(days);
        }
    }

    private void CalPrev_Click(object sender, RoutedEventArgs e) => BuildCalendar(_calMonth.AddMonths(-1));

    private void CalNext_Click(object sender, RoutedEventArgs e) => BuildCalendar(_calMonth.AddMonths(1));

    private void CalDay_Click(object sender, RoutedEventArgs e)
    {
        if (_calendarTask == null || sender is not Button { CommandParameter: DateTime date }) return;

        var task = _calendarTask;
        CalendarPopup.IsOpen = false;
        task.DueDate = date;
    }

    private void BuildCalendar(DateTime month)
    {
        _calMonth = new DateTime(month.Year, month.Month, 1);
        CalTitle.Text = _calMonth.ToString(T("MonthYearFormat"), Culture);
        CalDays.Children.Clear();

        var offset = ((int)_calMonth.DayOfWeek + 6) % 7; // 周一为第一列
        var start = _calMonth.AddDays(-offset);
        var selected = _calendarTask?.DueDate?.Date;
        var today = DateTime.Today;

        for (var i = 0; i < 42; i++)
        {
            var date = start.AddDays(i);
            var button = new Button
            {
                Content = date.Day.ToString(CultureInfo.InvariantCulture),
                Style = (Style)FindResource("CalDayBtn"),
                CommandParameter = date
            };

            if (date.Month != _calMonth.Month)
                button.Foreground = ThemeManager.BrushFor("#B9C1CF", "Foreground");

            if (date == today && date != selected)
            {
                button.BorderBrush = ThemeManager.BrushFor("#C9D5FA", "BorderBrush");
                button.BorderThickness = new Thickness(1);
                button.FontWeight = FontWeights.SemiBold;
            }

            if (selected.HasValue && date == selected.Value)
                button.Tag = "selected";

            button.Click += CalDay_Click;
            CalDays.Children.Add(button);
        }
    }

    private void Priority_Checked(object sender, RoutedEventArgs e)
    {
        if (_suppressPriority || _current == null) return;
        if (sender is RadioButton radio && int.TryParse(radio.Tag?.ToString(), out var priority))
            _current.Priority = priority;
    }

    private void ListPicker_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;
        OpenListPicker(_current, ListPickerBtn);
    }

    private void OpenListPicker(TodoItem task, FrameworkElement anchor)
    {
        _listPickerTask = task;
        ListPickerPanel.Children.Clear();

        foreach (var list in AppStore.Lists)
        {
            var item = list;
            ListPickerPanel.Children.Add(CreateListPickerItem(item, item.Id == task.ListId, () =>
            {
                ListPickerPopup.IsOpen = false;
                task.ListId = item.Id;
            }));
        }

        ListPickerPanel.Children.Add(new Border
        {
            Height = 1,
            Background = ThemeManager.BrushFor("#EDF1F7", "Background"),
            Margin = new Thickness(8, 5, 8, 5)
        });

        ListPickerPanel.Children.Add(CreateMenuButton(T("NewListMenu"), IconPlus, false, () =>
        {
            ListPickerPopup.IsOpen = false;
            AddList(true);
        }));

        ListPickerPopup.PlacementTarget = anchor;
        ListPickerPopup.Placement = PlacementMode.Bottom;
        ListPickerPopup.IsOpen = true;
    }

    private void OpenPriorityPicker(int current, Action<int> apply, FrameworkElement anchor)
    {
        PriorityPickerPanel.Children.Clear();

        foreach (var priority in new[] { 0, 1, 2, 3 })
        {
            var value = priority;
            PriorityPickerPanel.Children.Add(CreatePriorityPickerItem(value, value == current, () =>
            {
                PriorityPickerPopup.IsOpen = false;
                apply(value);
            }));
        }

        PriorityPickerPopup.PlacementTarget = anchor;
        PlacePopupAdaptive(PriorityPickerPopup, anchor, 168);
        PriorityPickerPopup.IsOpen = true;
    }

    private void PlacePopupAdaptive(Popup popup, FrameworkElement anchor, double logicalWidth)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var origin = anchor.PointToScreen(new Point(0, 0));
        var right = origin.X + anchor.ActualWidth * dpi.DpiScaleX;
        var width = logicalWidth * dpi.DpiScaleX;
        var workArea = SystemParameters.WorkArea;

        if (right + width + 24 > workArea.Right && origin.X - width - 24 > workArea.Left)
        {
            popup.Placement = PlacementMode.Left;
            popup.HorizontalOffset = -6;
        }
        else
        {
            popup.Placement = PlacementMode.Bottom;
            popup.HorizontalOffset = 0;
        }
    }

    private Button CreateMenuButton(string text, string iconData, bool danger, Action action)
    {
        var accent = ThemeManager.BrushFor(danger ? "#E5484D" : "#8A94A8", "Stroke");
        var button = new Button
        {
            Style = (Style)FindResource("MenuItemButton"),
            Padding = new Thickness(9, 0, 9, 0)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var icon = new Shapes.Path
        {
            Data = Geometry.Parse(iconData),
            Width = 14,
            Height = 14,
            Stretch = Stretch.Uniform,
            Fill = Brushes.Transparent,
            Stroke = accent,
            StrokeThickness = 1.5,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(icon);

        var label = new TextBlock
        {
            Text = text,
            FontSize = 12.5,
            Foreground = ThemeManager.BrushFor(danger ? "#D93F45" : "#263042", "Foreground"),
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);

        button.Content = grid;
        button.Click += (_, _) => action();
        return button;
    }

    private Button CreateListPickerItem(TodoList list, bool selected, Action action)
    {
        var button = new Button
        {
            Style = (Style)FindResource("MenuItemButton"),
            Padding = new Thickness(9, 0, 9, 0)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var dot = new Shapes.Ellipse
        {
            Width = 8,
            Height = 8,
            Fill = RawBrush(list.Color),
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(dot);

        var label = new TextBlock
        {
            Text = list.Name,
            FontSize = 12.5,
            Foreground = ThemeManager.BrushFor("#263042", "Foreground"),
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 150
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);

        if (selected)
        {
            var check = new Shapes.Path
            {
                Data = Geometry.Parse(IconCheck),
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                Fill = Brushes.Transparent,
                Stroke = ThemeManager.BrushFor("#5B7CFA", "Stroke"),
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(check, 2);
            grid.Children.Add(check);
        }

        button.Content = grid;
        button.Click += (_, _) => action();
        return button;
    }

    private Button CreatePriorityPickerItem(int priority, bool selected, Action action)
    {
        var button = new Button
        {
            Style = (Style)FindResource("MenuItemButton"),
            Padding = new Thickness(9, 0, 9, 0)
        };

        var grid = new Grid();
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(24) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var color = PriorityColor(priority);
        var flag = new Shapes.Path
        {
            Data = Geometry.Parse("M3,1.5 V14.5 M3,2 H12 L9.6,5.4 L12,8.8 H3"),
            Width = 13,
            Height = 13,
            Stretch = Stretch.Uniform,
            Fill = Brushes.Transparent,
            Stroke = ThemeManager.BrushFor(color, "Stroke"),
            StrokeThickness = 1.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            StrokeLineJoin = PenLineJoin.Round,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center
        };
        grid.Children.Add(flag);

        var label = new TextBlock
        {
            Text = PriorityLabel(priority),
            FontSize = 12.5,
            Foreground = ThemeManager.BrushFor(priority == 0 ? "#6C778C" : color, "Foreground"),
            FontWeight = priority == 0 ? FontWeights.Normal : FontWeights.SemiBold,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(label, 1);
        grid.Children.Add(label);

        if (selected)
        {
            var check = new Shapes.Path
            {
                Data = Geometry.Parse(IconCheck),
                Width = 14,
                Height = 14,
                Stretch = Stretch.Uniform,
                Fill = Brushes.Transparent,
                Stroke = ThemeManager.BrushFor(color, "Stroke"),
                StrokeThickness = 1.8,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 0, 0, 0)
            };
            Grid.SetColumn(check, 2);
            grid.Children.Add(check);
        }

        button.Content = grid;
        button.Click += (_, _) => action();
        return button;
    }

    private static string PriorityLabel(int priority) => PriorityName(priority);

    private static string PriorityColor(int priority) => priority switch
    {
        3 => "#E5484D",
        2 => "#E8890C",
        1 => "#3B82F6",
        _ => "#A5ADBF"
    };

    private static Brush RawBrush(string? color)
    {
        try
        {
            var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(color ?? "#5B7CFA")!;
            if (brush.CanFreeze) brush.Freeze();
            return brush;
        }
        catch
        {
            return Brushes.Gray;
        }
    }

    private void DeleteTask_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;

        if (!ConfirmDialog.Ask(this, T("DeleteTaskTitle"), F("DeleteTaskMsg", _current.Title),
                T("DeleteTask"), true, T("DeleteTaskSub"))) return;

        RemoveTaskInternal(_current);
        Persist();
        Rebuild();
    }

    private void RemoveTaskInternal(TodoItem task)
    {
        foreach (var image in task.Images.ToList())
            AppStore.DeleteImageFile(image);

        AppStore.Tasks.Remove(task);
        if (ReferenceEquals(_current, task)) SelectTask(null);
    }

    // ==================== Markdown 导入导出 ====================

    private void Settings_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new SettingsDialog(this, AppPaths.DataDir);
        var result = dialog.ShowDialog();

        if (result == true && !string.IsNullOrWhiteSpace(dialog.SelectedDirectory))
            ChangeDataDirectory(dialog.SelectedDirectory!);
    }

    private void ChangeDataDirectory(string selected)
    {
        string current;
        string target;
        try
        {
            current = Path.GetFullPath(AppPaths.DataDir);
            target = Path.GetFullPath(selected);
        }
        catch
        {
            ConfirmDialog.Info(this, T("FolderUnusableTitle"), T("InvalidPathMsg"));
            return;
        }

        if (string.Equals(NormalizeDirectory(target), NormalizeDirectory(current),
                StringComparison.OrdinalIgnoreCase))
        {
            ShowToast(T("AlreadyCurrentFolder"));
            return;
        }

        if (IsSubPath(target, current) || IsSubPath(current, target))
        {
            ConfirmDialog.Info(this, T("CannotUseFolderTitle"), T("NestedFolderMsg"));
            return;
        }

        var hasData = DataDirectoryService.HasData(target);
        if (hasData)
        {
            if (!DataDirectoryService.IsValidData(target))
            {
                ConfirmDialog.Info(this, T("CannotUseFolderTitle"), T("InvalidDataJsonMsg"));
                return;
            }

            if (!ConfirmDialog.Ask(this, T("SwitchDataTitle"),
                    F("SwitchDataMsg", target),
                    T("SwitchAndRestart"), false, T("SwitchDataSub"))) return;
        }
        else
        {
            if (!ConfirmDialog.Ask(this, T("ChangeDataTitle"),
                    F("ChangeDataMsg", target),
                    T("CopyAndRestart"), false, T("ChangeDataSub"))) return;
        }

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            if (!hasData)
            {
                AppStore.Save();
                DataDirectoryService.CopyData(current, target);
            }

            AppSettings.SaveDataDirectory(target);
        }
        catch (Exception ex)
        {
            ConfirmDialog.Info(this, T("ChangeDataFailedTitle"), F("CopyDataFailedMsg", ex.Message));
            return;
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }

        RestartApplication();
    }

    private static string NormalizeDirectory(string path)
        => path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

    private static bool IsSubPath(string child, string parent)
    {
        var childPath = NormalizeDirectory(Path.GetFullPath(child)) + Path.DirectorySeparatorChar;
        var parentPath = NormalizeDirectory(Path.GetFullPath(parent)) + Path.DirectorySeparatorChar;
        return childPath.StartsWith(parentPath, StringComparison.OrdinalIgnoreCase);
    }

    private void RestartApplication()
    {
        var exe = Environment.ProcessPath;
        if (!string.IsNullOrWhiteSpace(exe) && File.Exists(exe))
        {
            try
            {
                var arguments = $"/c timeout /t 2 /nobreak >nul & start \"\" \"{exe}\"";
                Process.Start(new ProcessStartInfo("cmd.exe", arguments)
                {
                    CreateNoWindow = true,
                    UseShellExecute = false,
                    WindowStyle = ProcessWindowStyle.Hidden
                });
            }
            catch
            {
                // 启动失败时用户可手动重新打开
            }
        }

        Application.Current.Shutdown();
    }

    private void DataMenu_Click(object sender, RoutedEventArgs e)
    {
        DataMenuPanel.Children.Clear();
        DataMenuPanel.Children.Add(CreateMenuButton(T("ExportMenu"), IconExport, false, () =>
        {
            DataPopup.IsOpen = false;
            ExportMarkdown();
        }));
        DataMenuPanel.Children.Add(CreateMenuButton(T("ImportMenu"), IconImport, false, () =>
        {
            DataPopup.IsOpen = false;
            ImportMarkdown();
        }));

        DataPopup.PlacementTarget = DataMenuBtn;
        DataPopup.Placement = PlacementMode.Top;
        DataPopup.IsOpen = true;
    }

    private void ExportMarkdown()
    {
        if (AppStore.Tasks.Count == 0)
        {
            ConfirmDialog.Info(this, T("NothingToExportTitle"), T("NothingToExportMsg"));
            return;
        }

        var dialog = new SaveFileDialog
        {
            Title = T("ExportDialogTitle"),
            FileName = $"Todo-{DateTime.Now:yyyyMMdd}.md",
            DefaultExt = ".md",
            AddExtension = true,
            OverwritePrompt = true,
            Filter = T("FilterMarkdownAll")
        };

        if (dialog.ShowDialog(this) != true) return;

        var imageCount = AppStore.Tasks.Sum(t => t.Images.Count);
        string? originalsRoot = null;

        if (imageCount > 0)
        {
            var exportOriginals = ConfirmDialog.Ask(
                this,
                T("ExportAskTitle"),
                T("ExportAskMsg"),
                T("ExportWithOriginals"),
                false,
                T("ExportAskSub"),
                T("ExportDocOnly"));

            if (exportOriginals)
            {
                var folderDialog = new OpenFolderDialog
                {
                    Title = T("PickOriginalsFolder"),
                    Multiselect = false
                };
                if (folderDialog.ShowDialog(this) == true)
                    originalsRoot = folderDialog.FolderName;
            }
        }

        try
        {
            Mouse.OverrideCursor = Cursors.Wait;
            var result = MarkdownService.Export(AppStore.Tasks, AppStore.Lists, dialog.FileName);

            var copied = 0;
            var originalError = false;
            if (!string.IsNullOrWhiteSpace(originalsRoot))
            {
                try
                {
                    copied = MarkdownService.ExportOriginalImages(AppStore.Tasks, dialog.FileName, originalsRoot!);
                }
                catch
                {
                    originalError = true;
                }
            }

            if (originalError)
            {
                ShowToast(T("ExportOriginalsFailedToast"), false);
                return;
            }

            var message = F("ExportedTasks", result.TaskCount);
            if (result.EmbeddedImageCount > 0) message += F("ExportedImagesPart", result.EmbeddedImageCount);
            if (copied > 0) message += F("ExportedOriginalsPart", copied);
            if (result.SkippedImageCount > 0) message += F("ExportedSkippedPart", result.SkippedImageCount);
            ShowToast(message);
        }
        catch
        {
            ShowToast(T("ExportFailedToast"), false);
        }
        finally
        {
            Mouse.OverrideCursor = null;
        }
    }

    private void ImportMarkdown()
    {
        var dialog = new OpenFileDialog
        {
            Title = T("ImportDialogTitle"),
            Multiselect = false,
            Filter = T("FilterMarkdownImport")
        };

        if (dialog.ShowDialog(this) != true) return;

        MarkdownImportResult parsed;
        try
        {
            parsed = MarkdownService.Parse(File.ReadAllText(dialog.FileName),
                Path.GetDirectoryName(dialog.FileName));
        }
        catch
        {
            ShowToast(T("ReadFileFailedToast"), false);
            return;
        }

        if (parsed.Tasks.Count == 0)
        {
            ConfirmDialog.Info(this, T("NoTasksFoundTitle"), T("NoTasksFoundMsg"));
            return;
        }

        var listCount = parsed.Tasks
            .Select(t => string.IsNullOrWhiteSpace(t.ListName) ? T("Uncategorized") : t.ListName!)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        var imageCount = parsed.Tasks.Sum(t => t.ImagePaths.Count + t.ImageDataUris.Count);
        var subTaskCount = parsed.Tasks.Sum(t => t.SubTasks.Count);

        var importMessage = F("ImportMsgSummary", parsed.Tasks.Count, listCount);
        if (imageCount > 0) importMessage += F("ImportMsgImages", imageCount);
        if (subTaskCount > 0) importMessage += F("ImportMsgSubTasks", subTaskCount);
        importMessage += T("ImportMsgKeepExisting");

        if (!ConfirmDialog.Ask(this, T("ImportDialogTitle"), importMessage,
                T("ImportConfirm"), false, T("ImportSub"))) return;

        var palette = new[] { "#5B7CFA", "#22B8A6", "#F59E0B", "#E5484D", "#8B5CF6", "#EC4899", "#0EA5E9" };

        TodoList ResolveList(string? name)
        {
            var displayName = string.IsNullOrWhiteSpace(name) ? T("Uncategorized") : name!.Trim();
            var existing = AppStore.Lists.FirstOrDefault(l =>
                string.Equals(l.Name, displayName, StringComparison.OrdinalIgnoreCase));
            if (existing != null) return existing;

            var created = new TodoList
            {
                Name = displayName,
                Color = palette[AppStore.Lists.Count % palette.Length]
            };
            AppStore.Lists.Add(created);
            return created;
        }

        var imported = new List<TodoItem>();
        var importedImages = 0;
        foreach (var entry in parsed.Tasks)
        {
            var target = ResolveList(entry.ListName);
            var task = new TodoItem
            {
                Title = entry.Title,
                Notes = entry.Notes,
                ListId = target.Id,
                IsCompleted = entry.IsCompleted,
                DueDate = entry.DueDate,
                Priority = entry.Priority,
                CreatedAt = entry.CreatedAt ?? DateTime.Now,
                CompletedAt = entry.IsCompleted ? entry.CompletedAt ?? DateTime.Now : null
            };

            foreach (var subTask in entry.SubTasks)
            {
                task.SubTasks.Add(new SubTask
                {
                    Title = subTask.Title,
                    IsCompleted = task.IsCompleted || subTask.IsCompleted,
                    Priority = subTask.Priority
                });
            }

            foreach (var imagePath in entry.ImagePaths)
            {
                try
                {
                    task.Images.Add(AppStore.ImportImage(imagePath));
                    importedImages++;
                }
                catch
                {
                    // 单张图片失败不影响任务
                }
            }

            foreach (var dataUri in entry.ImageDataUris)
            {
                if (AppStore.TryImportDataUri(dataUri, out var fileName))
                {
                    task.Images.Add(fileName);
                    importedImages++;
                }
            }

            AppStore.Tasks.Add(task);
            Attach(task);
            imported.Add(task);
        }

        Persist();

        _filter = ViewFilter.All;
        _listId = null;
        _suppressFilter = true;
        NavAll.IsChecked = true;
        ListsBox.SelectedItem = null;
        _suppressFilter = false;
        Rebuild();

        if (imported.Count > 0) SelectTask(imported[0]);
        var doneMessage = F("ImportedTasks", imported.Count);
        if (importedImages > 0) doneMessage += F("ImportedImagesPart", importedImages);
        ShowToast(doneMessage);
    }

    // ==================== 图片 ====================

    private void AddImage_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null) return;

        var dialog = new OpenFileDialog
        {
            Title = T("PickImagesTitle"),
            Multiselect = true,
            Filter = T("FilterImages")
        };

        if (dialog.ShowDialog(this) != true) return;

        var added = AddImageFiles(_current, dialog.FileNames);
        if (added == 0) return;

        Persist();
        ShowToast(added == 1 ? T("AddedOneImageToast") : F("AddedImagesToast", added));
    }

    private void ImageSection_MouseDown(object sender, MouseButtonEventArgs e)
        => ImageSection.Focus();

    private void PasteImage_Click(object sender, RoutedEventArgs e) => TryPasteImage(true);

    private bool TryPasteImage(bool notify)
    {
        if (_current == null)
        {
            if (notify) ShowToast(T("SelectTaskFirstToast"), false);
            return false;
        }

        try
        {
            if (TryGetClipboardBitmap(out var bitmap))
            {
                _current.Images.Add(SaveBitmap(bitmap!));
                Persist();
                if (notify) ShowToast(T("PastedOneImageToast"));
                return true;
            }

            if (Clipboard.ContainsData(DataFormats.FileDrop) && Clipboard.GetData(DataFormats.FileDrop) is string[] files)
            {
                var added = AddImageFiles(_current, files);
                if (added > 0)
                {
                    Persist();
                    if (notify) ShowToast(added == 1 ? T("PasteAddedOneToast") : F("PasteAddedImagesToast", added));
                    return true;
                }
            }
        }
        catch
        {
            if (notify) ShowToast(T("ClipboardFailedToast"), false);
            return false;
        }

        if (notify) ShowToast(T("NoClipboardImageToast"), false);
        return false;
    }

    private static int AddImageFiles(TodoItem task, IEnumerable<string> files)
    {
        var added = 0;
        foreach (var file in files)
        {
            if (!AppStore.SupportedImageExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                continue;
            try
            {
                task.Images.Add(AppStore.ImportImage(file));
                added++;
            }
            catch
            {
                // 跳过无法读取的文件
            }
        }

        return added;
    }

    private static bool TryGetClipboardBitmap(out BitmapSource? bitmap)
    {
        bitmap = null;

        // 某些应用只提供 PNG 格式；优先用它，能保留图片自带的透明通道。
        try
        {
            if (Clipboard.ContainsData("PNG") && Clipboard.GetData("PNG") is MemoryStream png)
            {
                if (png.CanSeek) png.Position = 0;
                var decoder = new PngBitmapDecoder(
                    png,
                    BitmapCreateOptions.PreservePixelFormat,
                    BitmapCacheOption.OnLoad);
                if (decoder.Frames.Count > 0)
                {
                    bitmap = decoder.Frames[0];
                    bitmap.Freeze();
                    return true;
                }
            }
        }
        catch
        {
            // 继续尝试系统位图格式
        }

        try
        {
            if (Clipboard.ContainsImage() && Clipboard.GetImage() is { } image)
            {
                bitmap = image;
                return true;
            }
        }
        catch
        {
            // 交由调用方提示读取失败
        }

        return false;
    }

    private static string SaveBitmap(BitmapSource bitmap)
    {
        bitmap = NormalizeBitmap(bitmap);
        Directory.CreateDirectory(AppPaths.ImagesDir);
        var fileName = Guid.NewGuid().ToString("N") + ".png";
        using var stream = File.Create(Path.Combine(AppPaths.ImagesDir, fileName));
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        encoder.Save(stream);
        return fileName;
    }

    private static BitmapSource NormalizeBitmap(BitmapSource bitmap)
    {
        if (bitmap.PixelWidth <= 0 || bitmap.PixelHeight <= 0) return bitmap;

        var bgra = bitmap.Format == PixelFormats.Bgra32
            ? bitmap
            : new FormatConvertedBitmap(bitmap, PixelFormats.Bgra32, null, 0);

        var stride = bgra.PixelWidth * 4;
        var pixels = new byte[stride * bgra.PixelHeight];
        bgra.CopyPixels(pixels, stride, 0);

        var hasAlpha = false;
        for (var i = 3; i < pixels.Length; i += 4)
        {
            if (pixels[i] != 0)
            {
                hasAlpha = true;
                break;
            }
        }

        // 24 位 DIB 剪贴板数据会被 WPF 转成 Alpha 全为 0 的 BGRA 位图，
        // 直接编码后图片会完全透明。这里补成不透明，保留原始 RGB。
        if (hasAlpha) return bgra;

        for (var i = 3; i < pixels.Length; i += 4)
            pixels[i] = 255;

        var opaque = BitmapSource.Create(
            bgra.PixelWidth,
            bgra.PixelHeight,
            bgra.DpiX,
            bgra.DpiY,
            PixelFormats.Bgra32,
            null,
            pixels,
            stride);
        opaque.Freeze();
        return opaque;
    }

    private void ImageDelete_Click(object sender, RoutedEventArgs e)
    {
        if (_current == null || sender is not Button button) return;
        if (button.Tag is not string fileName) return;

        _current.Images.Remove(fileName);
        AppStore.DeleteImageFile(fileName);
        Persist();
    }

    private void ImageTile_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (_current == null) return;
        if (sender is not FrameworkElement element || element.DataContext is not string fileName) return;

        var index = _current.Images.IndexOf(fileName);
        OpenPreview(_current, index < 0 ? 0 : index);
        e.Handled = true;
    }

    private void CardImage_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is FrameworkElement { DataContext: TodoItem task } && task.Images.Count > 0)
        {
            OpenPreview(task, 0);
            e.Handled = true;
        }
    }

    private void Detail_DragOver(object sender, DragEventArgs e)
    {
        var supported = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.Bitmap);
        e.Effects = supported ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void Detail_Drop(object sender, DragEventArgs e)
    {
        if (_current == null) return;

        var added = 0;
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            added = AddImageFiles(_current, files);
        }
        else if (e.Data.GetDataPresent(DataFormats.Bitmap) && e.Data.GetData(DataFormats.Bitmap) is BitmapSource bitmap)
        {
            _current.Images.Add(SaveBitmap(bitmap));
            added = 1;
        }

        if (added > 0)
        {
            Persist();
            ShowToast(added == 1 ? T("AddedOneImageToast") : F("AddedImagesToast", added));
        }
    }

    // ==================== 预览层 ====================

    private void OpenPreview(TodoItem task, int index)
    {
        if (task.Images.Count == 0) return;

        _previewImages = task.Images.ToList();
        _previewIndex = Math.Clamp(index, 0, _previewImages.Count - 1);
        PreviewLayer.Visibility = Visibility.Visible;
        RenderPreview();
    }

    private void RenderPreview()
    {
        if (_previewImages.Count == 0) return;

        var converter = (ImageThumbConverter)Application.Current.Resources["ImgThumb"];
        PreviewImage.Source = converter.Convert(_previewImages[_previewIndex], typeof(ImageSource), 1800, Culture) as ImageSource;

        var multiple = _previewImages.Count > 1;
        PreviewCounter.Text = multiple ? $"{_previewIndex + 1} / {_previewImages.Count}" : string.Empty;
        PreviewCounter.Visibility = multiple ? Visibility.Visible : Visibility.Collapsed;
        PreviewHint.Margin = multiple ? new Thickness(10, 0, 0, 0) : new Thickness(0);
        PreviewHint.Text = multiple ? T("PreviewHintMulti") : T("PreviewHintSingle");
        PrevButton.Visibility = multiple ? Visibility.Visible : Visibility.Collapsed;
        NextButton.Visibility = multiple ? Visibility.Visible : Visibility.Collapsed;
    }

    private void StepPreview(int delta)
    {
        if (_previewImages.Count <= 1) return;
        _previewIndex = (_previewIndex + delta + _previewImages.Count) % _previewImages.Count;
        RenderPreview();
    }

    private void PreviewPrev_Click(object sender, RoutedEventArgs e) => StepPreview(-1);

    private void PreviewNext_Click(object sender, RoutedEventArgs e) => StepPreview(1);

    private void PreviewLayer_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.OriginalSource is Image) return;
        ClosePreview();
    }

    private void PreviewClose_Click(object sender, RoutedEventArgs e) => ClosePreview();

    private void ClosePreview()
    {
        PreviewLayer.Visibility = Visibility.Collapsed;
        PreviewImage.Source = null;
        _previewImages = new List<string>();
        _previewIndex = 0;
    }

    private void ShowToast(string message, bool success = true)
    {
        ToastIcon.Data = Geometry.Parse(success
            ? "M2,7 L5.5,10.5 L12,3.5"
            : "M8,2.2 A5.8,5.8 0 1 1 7.99,2.2 Z M8,7 V11.5 M8,4.8 V4.9");
        ToastIcon.Stroke = ThemeManager.BrushFor(success ? "#6EE7B7" : "#9DB4FF", "Stroke");
        ToastText.Text = message;
        ToastHost.Visibility = Visibility.Visible;
        ToastHost.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(140)));
        _toastTimer.Stop();
        _toastTimer.Start();
    }

    // ==================== 搜索 ====================

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        _search = SearchBox.Text ?? string.Empty;
        Rebuild();
    }

    // ==================== 窗口行为 ====================

    private void Persist()
    {
        AppStore.Save();
        UpdateSaveHint();
    }

    private void UpdateSaveHint()
    {
        SaveHint.Text = F("SavedAt", DateTime.Now.ToString("HH:mm", Culture));
    }

    private void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        if (e.ButtonState != MouseButtonState.Pressed) return;
        try
        {
            if (WindowState == WindowState.Maximized) WindowState = WindowState.Normal;
            DragMove();
        }
        catch
        {
            // ignore
        }
    }

    private void Min_Click(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void Max_Click(object sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize()
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void SyncWindowState()
    {
        var maximized = WindowState == WindowState.Maximized;
        MaxIcon.Visibility = maximized ? Visibility.Collapsed : Visibility.Visible;
        RestoreIcon.Visibility = maximized ? Visibility.Visible : Visibility.Collapsed;
        RootBorder.BorderThickness = maximized ? new Thickness(0) : new Thickness(1);
    }

    private void Window_StateChanged(object sender, EventArgs e) => SyncWindowState();

    private static readonly BlockingCollection<string> ClipboardCopyQueue = new();
    private static readonly object ClipboardCopyLock = new();
    private static System.Threading.Thread? _clipboardCopyThread;

    private static void CopyTextToClipboardAsync(string text)
    {
        // 用单独一个 STA 线程按顺序写剪贴板：既不阻塞 UI，也避免连续复制时旧内容覆盖新内容。
        ClipboardCopyQueue.Add(text);
        lock (ClipboardCopyLock)
        {
            if (_clipboardCopyThread != null) return;
            _clipboardCopyThread = new System.Threading.Thread(ClipboardCopyWorker)
            {
                IsBackground = true,
                Name = "TodoClipboardCopy"
            };
            _clipboardCopyThread.SetApartmentState(System.Threading.ApartmentState.STA);
            _clipboardCopyThread.Start();
        }
    }

    private static void ClipboardCopyWorker()
    {
        foreach (var text in ClipboardCopyQueue.GetConsumingEnumerable())
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                if (SetClipboardTextNative(text)) break;
                System.Threading.Thread.Sleep(40);
            }
        }
    }

    // 直接把文本放进 Win32 剪贴板（CF_UNICODETEXT），不要让后台 OLE 线程持有剪贴板数据；
    // 否则 WPF 在粘贴时还要回连那个没有消息循环的线程，界面会再次卡住。
    private const uint CfUnicodeText = 13;
    private const uint CfBitmap = 2;
    private const uint CfDib = 8;
    private const uint CfHDrop = 15;
    private const uint CfDibV5 = 17;
    private const uint GmemMoveable = 0x0002;

    private static readonly uint PngClipboardFormat = RegisterClipboardFormat("PNG");

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool IsClipboardFormatAvailable(uint format);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint RegisterClipboardFormat(string lpszFormat);

    private static bool ClipboardHasImageOrFiles()
        => IsClipboardFormatAvailable(CfDib)
           || IsClipboardFormatAvailable(CfBitmap)
           || IsClipboardFormatAvailable(CfDibV5)
           || IsClipboardFormatAvailable(CfHDrop)
           || (PngClipboardFormat != 0 && IsClipboardFormatAvailable(PngClipboardFormat));

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, nuint dwBytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalUnlock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalFree(IntPtr hMem);

    private static bool SetClipboardTextNative(string text)
    {
        if (!OpenClipboard(IntPtr.Zero)) return false;
        try
        {
            if (!EmptyClipboard()) return false;

            var bytes = Encoding.Unicode.GetBytes(text + "\0");
            var handle = GlobalAlloc(GmemMoveable, (nuint)bytes.Length);
            if (handle == IntPtr.Zero) return false;

            var pointer = GlobalLock(handle);
            if (pointer == IntPtr.Zero)
            {
                GlobalFree(handle);
                return false;
            }

            try
            {
                Marshal.Copy(bytes, 0, pointer, bytes.Length);
            }
            finally
            {
                GlobalUnlock(handle);
            }

            if (SetClipboardData(CfUnicodeText, handle) == IntPtr.Zero)
            {
                GlobalFree(handle);
                return false;
            }

            // SetClipboardData 成功后内存归系统所有，不能再 GlobalFree。
            return true;
        }
        finally
        {
            CloseClipboard();
        }
    }

    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (PreviewLayer.Visibility == Visibility.Visible)
        {
            if (e.Key == Key.Left)
            {
                StepPreview(-1);
                e.Handled = true;
                return;
            }

            if (e.Key == Key.Right)
            {
                StepPreview(1);
                e.Handled = true;
                return;
            }
        }

        if (e.Key == Key.Escape)
        {
            if (PreviewLayer.Visibility == Visibility.Visible)
            {
                ClosePreview();
                e.Handled = true;
            }
            else if (CalendarPopup.IsOpen)
            {
                CalendarPopup.IsOpen = false;
                e.Handled = true;
            }
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            if (e.Key == Key.F)
            {
                SearchBox.Focus();
                SearchBox.SelectAll();
                e.Handled = true;
            }
            else if (e.Key == Key.N)
            {
                AddBox.Focus();
                e.Handled = true;
            }
            else if (e.Key == Key.C)
            {
                // WPF 原生复制会在 UI 线程同步写系统剪贴板；剪贴板被其他程序占用时
                // 会把界面卡住近一秒。这里把写剪贴板放到独立 STA 线程，复制立即返回。
                if (Keyboard.FocusedElement is TextBox { SelectionLength: > 0 } textBox)
                {
                    CopyTextToClipboardAsync(textBox.SelectedText);
                    e.Handled = true;
                }
            }
            else if (e.Key == Key.V)
            {
                // 图片只在“图片附件”区域粘贴；笔记、子任务等文本框里 Ctrl+V
                // 始终是普通文本粘贴，避免在打字时误加图片。
                if (PreviewLayer.Visibility == Visibility.Visible) return;
                if (Keyboard.FocusedElement is TextBoxBase) return;
                if (!ImageSection.IsKeyboardFocusWithin) return;

                if (ClipboardHasImageOrFiles())
                {
                    TryPasteImage(true);
                    e.Handled = true;
                }
            }
        }
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        _saveTimer.Stop();
        AppStore.Save();
    }

    // ==================== Win11 圆角 ====================

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        try
        {
            var handle = new WindowInteropHelper(this).Handle;
            var preference = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
        }
        catch
        {
            // 旧系统忽略
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    // ==================== INotifyPropertyChanged ====================

    private void OnPropertyChanged(string name)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}








