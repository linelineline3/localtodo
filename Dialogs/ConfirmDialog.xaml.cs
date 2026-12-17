using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using TodoApp.Services;
using Localization = TodoApp.Services.Localization;

namespace TodoApp.Dialogs;

public partial class ConfirmDialog : Window
{
    public ConfirmDialog(string title, string message, string? confirmText = null,
        string? cancelText = null, bool showCancel = true, bool danger = true, string subtitle = "")
    {
        InitializeComponent();

        confirmText ??= Localization.T("Ok");
        cancelText ??= Localization.T("Cancel");

        TitleText.Text = title;
        MessageText.Text = message;
        OkButton.Content = confirmText;
        CancelButton.Content = cancelText;

        SubText.Text = subtitle;
        SubText.Visibility = string.IsNullOrWhiteSpace(subtitle) ? Visibility.Collapsed : Visibility.Visible;
        CancelButton.Visibility = showCancel ? Visibility.Visible : Visibility.Collapsed;

        if (danger)
        {
            OkButton.Style = (Style)FindResource("BtnDanger");
            IconPath.Data = Geometry.Parse("M8,1.6 L15,14 H1 Z M8,6 V9.4 M8,11.4 V11.5");
            IconPath.Stroke = ThemeManager.BrushFor("#E5484D", "Foreground");
            IconHost.Background = ThemeManager.BrushFor("#FDECEC", "Background");
        }
        else
        {
            OkButton.Style = (Style)FindResource("BtnPrimary");
            IconPath.Data = Geometry.Parse("M8,1.5 A6.5,6.5 0 1 1 7.99,1.5 Z M8,7.2 V11.6 M8,4.8 V4.9");
            IconPath.Stroke = ThemeManager.BrushFor("#5B7CFA", "Stroke");
            IconHost.Background = ThemeManager.BrushFor("#EEF2FF", "Background");
        }
    }

    public static bool Ask(Window? owner, string title, string message, string? confirmText = null,
        bool danger = true, string subtitle = "", string? cancelText = null)
    {
        var dialog = new ConfirmDialog(title, message, confirmText, cancelText, true, danger, subtitle);
        Prepare(dialog, owner);
        return dialog.ShowDialog() == true;
    }

    public static void Info(Window? owner, string title, string message)
    {
        var dialog = new ConfirmDialog(title, message, Localization.T("GotIt"), string.Empty, false, false);
        Prepare(dialog, owner);
        dialog.ShowDialog();
    }

    private static void Prepare(ConfirmDialog dialog, Window? owner)
    {
        if (owner is { IsVisible: true })
        {
            dialog.Owner = owner;
            dialog.WindowStartupLocation = WindowStartupLocation.CenterOwner;
        }
        else
        {
            dialog.WindowStartupLocation = WindowStartupLocation.CenterScreen;
        }
    }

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
            DialogResult = false;
            e.Handled = true;
        }
        else if (e.Key == Key.Enter)
        {
            DialogResult = true;
            e.Handled = true;
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e) => DialogResult = true;

    private void Cancel_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
