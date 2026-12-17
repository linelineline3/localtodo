using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace TodoApp.Models;

public class SubTask : INotifyPropertyChanged
{
    private string _title = string.Empty;
    private bool _isCompleted;
    private int _priority;

    public Guid Id { get; set; } = Guid.NewGuid();

    public string Title
    {
        get => _title;
        set => Set(ref _title, value);
    }

    public bool IsCompleted
    {
        get => _isCompleted;
        set => Set(ref _isCompleted, value);
    }

    public int Priority
    {
        get => _priority;
        set => Set(ref _priority, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
