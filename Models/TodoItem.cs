using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using TodoApp.Services;

namespace TodoApp.Models;

public class TodoItem : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private string _notes = string.Empty;
    private bool _isCompleted;
    private DateTime? _dueDate;
    private int _priority;
    private Guid _listId;
    private bool _isSelected;
    private string _listName = string.Empty;
    private string _listColor = "#5B7CFA";
    private ObservableCollection<string> _images = new();
    private ObservableCollection<SubTask> _subTasks = new();
    private bool _showListBadge;

    public TodoItem()
    {
        HookImages();
        HookSubTasks();
    }

    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public DateTime? CompletedAt { get; set; }

    public Guid ListId
    {
        get => _listId;
        set => Set(ref _listId, value);
    }

    public string Title
    {
        get => _title;
        set => Set(ref _title, value);
    }

    public string Notes
    {
        get => _notes;
        set => Set(ref _notes, value);
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set => Set(ref _isCompleted, value);
    }

    public DateTime? DueDate
    {
        get => _dueDate;
        set => Set(ref _dueDate, value);
    }

    public int Priority
    {
        get => _priority;
        set => Set(ref _priority, value);
    }

    public ObservableCollection<string> Images
    {
        get => _images;
        set
        {
            _images = value ?? new ObservableCollection<string>();
            HookImages();
            OnPropertyChanged(nameof(HasImages));
            OnPropertyChanged(nameof(CoverImage));
        }
    }

    public ObservableCollection<SubTask> SubTasks
    {
        get => _subTasks;
        set
        {
            if (ReferenceEquals(_subTasks, value)) return;
            _subTasks = value ?? new ObservableCollection<SubTask>();
            HookSubTasks();
            OnPropertyChanged(nameof(HasSubTasks));
            OnPropertyChanged(nameof(SubTaskProgressText));
            OnPropertyChanged(nameof(SubTaskDoneCount));
            OnPropertyChanged(nameof(SubTaskTotal));
        }
    }

    [JsonIgnore]
    public bool HasSubTasks => _subTasks.Count > 0;

    [JsonIgnore]
    public int SubTaskDoneCount => _subTasks.Count(t => t.IsCompleted);

    [JsonIgnore]
    public int SubTaskTotal => _subTasks.Count;

    [JsonIgnore]
    public string SubTaskProgressText => $"{SubTaskDoneCount}/{SubTaskTotal}";

    [JsonIgnore]
    public bool IsSelected
    {
        get => _isSelected;
        set => Set(ref _isSelected, value);
    }

    [JsonIgnore]
    public string ListName
    {
        get => _listName;
        set => Set(ref _listName, value);
    }

    [JsonIgnore]
    public string ListColor
    {
        get => _listColor;
        set => Set(ref _listColor, value);
    }

    [JsonIgnore]
    public bool ShowListBadge
    {
        get => _showListBadge;
        set => Set(ref _showListBadge, value);
    }

    [JsonIgnore]
    public bool HasImages => _images.Count > 0;

    [JsonIgnore]
    public string? CoverImage => _images.Count > 0 ? Path.Combine(AppPaths.ImagesDir, _images[0]) : null;

    public void EnsureSubscribed()
    {
        HookImages();
        HookSubTasks();
    }

    /// <summary>语言切换后让依赖本地化的日期、优先级、清单名等绑定重新计算。</summary>
    public void RefreshLocalizedBindings()
    {
        OnPropertyChanged(nameof(CreatedAt));
        OnPropertyChanged(nameof(DueDate));
        OnPropertyChanged(nameof(IsCompleted));
        OnPropertyChanged(nameof(Priority));
        OnPropertyChanged(nameof(ListName));
    }

    private void HookImages()
    {
        _images.CollectionChanged -= Images_CollectionChanged;
        _images.CollectionChanged += Images_CollectionChanged;
    }

    private void HookSubTasks()
    {
        _subTasks.CollectionChanged -= SubTasks_CollectionChanged;
        _subTasks.CollectionChanged += SubTasks_CollectionChanged;

        foreach (var subTask in _subTasks)
        {
            subTask.PropertyChanged -= SubTask_PropertyChanged;
            subTask.PropertyChanged += SubTask_PropertyChanged;
        }
    }

    private void Images_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(HasImages));
        OnPropertyChanged(nameof(CoverImage));
    }

    private void SubTasks_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
        {
            foreach (SubTask subTask in e.OldItems)
                subTask.PropertyChanged -= SubTask_PropertyChanged;
        }

        if (e.NewItems != null)
        {
            foreach (SubTask subTask in e.NewItems)
                subTask.PropertyChanged += SubTask_PropertyChanged;
        }

        OnPropertyChanged(nameof(HasSubTasks));
        OnPropertyChanged(nameof(SubTaskDoneCount));
        OnPropertyChanged(nameof(SubTaskTotal));
        OnPropertyChanged(nameof(SubTaskProgressText));
    }

    private void SubTask_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // 子任务的标题、完成状态和优先级都会影响父任务的保存与展示。
        OnPropertyChanged(nameof(SubTaskDoneCount));
        OnPropertyChanged(nameof(SubTaskProgressText));
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        OnPropertyChanged(name);
    }

    private void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
