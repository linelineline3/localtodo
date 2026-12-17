using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using TodoApp.Dialogs;
using TodoApp.Services;
using Localization = TodoApp.Services.Localization;

namespace TodoApp;

public partial class App : Application
{
    private Mutex? _instanceMutex;

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _instanceMutex = new Mutex(true, @"Local\TodoApp.SingleInstance.7F2C", out var createdNew);
        if (!createdNew)
        {
            ActivateExisting();
            Shutdown();
            return;
        }

        // 语言要在加载数据和创建窗口之前确定：示例数据、转换器、XAML 文案都依赖它。
        Localization.Initialize(AppSettings.LoadLanguage());
        ThemeManager.Initialize(AppSettings.LoadTheme(), AppSettings.LoadThemeImage());

        DispatcherUnhandledException += (_, args) =>
        {
            LogError(args.Exception);
            var message = Localization.F("UnexpectedErrorMsg", args.Exception.Message);
            if (MainWindow is { IsVisible: true } window)
                ConfirmDialog.Info(window, Localization.T("UnexpectedErrorTitle"), message);
            else
                MessageBox.Show(message, "Todo", MessageBoxButton.OK, MessageBoxImage.Warning);
            args.Handled = true;
        };

        AppStore.Load();
        var win = new MainWindow();
        MainWindow = win;
        win.Show();
    }

    private static void ActivateExisting()
    {
        try
        {
            var current = Process.GetCurrentProcess();
            foreach (var process in Process.GetProcessesByName(current.ProcessName))
            {
                if (process.Id == current.Id) continue;
                var handle = process.MainWindowHandle;
                if (handle == IntPtr.Zero) continue;
                ShowWindow(handle, 9); // SW_RESTORE
                SetForegroundWindow(handle);
                break;
            }
        }
        catch
        {
            // ignore
        }
    }

    private static void LogError(Exception exception)
    {
        try
        {
            Directory.CreateDirectory(AppPaths.DataDir);
            File.AppendAllText(Path.Combine(AppPaths.DataDir, "error.log"),
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {exception}\n\n");
        }
        catch
        {
            // ignore
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _instanceMutex?.Dispose();
        base.OnExit(e);
    }
}
