using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using TodoApp.Services;

namespace TodoApp.Dialogs;

public partial class SettingsDialog : Window
{
    public string? SelectedDirectory { get; private set; }

    public SettingsDialog(Window owner, string currentDirectory)
    {
        InitializeComponent();

        Owner = owner;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        PathText.Text = currentDirectory;
        VersionText.Text = $"Todo {Assembly.GetExecutingAssembly().GetName().Version?.ToString(3)} · 本地存储";

        if (AppPaths.IsOverridden)
        {
            ChangeButton.IsEnabled = false;
            HintText.Text = "当前数据位置由环境变量 TODOAPP_DATA_DIR 指定，设置不可更改。";
        }
    }

    private void Change_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "选择数据保存文件夹",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true) return;

        SelectedDirectory = dialog.FolderName;
        DialogResult = true;
    }

    private void Open_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            Process.Start(new ProcessStartInfo("explorer.exe", $"\"{AppPaths.DataDir}\"")
            {
                UseShellExecute = true
            });
        }
        catch
        {
            // 打开资源管理器失败时不做额外提示
        }
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Close();

    private void Root_MouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        try
        {
            DragMove();
        }
        catch
        {
            // ignore
        }
    }

    private void Window_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            e.Handled = true;
        }
    }
}
