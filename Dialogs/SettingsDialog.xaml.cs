using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;
using TodoApp.Services;
using Localization = TodoApp.Services.Localization;

namespace TodoApp.Dialogs;

public partial class SettingsDialog : Window
{
    private bool _languageInitializing;
    private bool _themeInitializing;
    private readonly string _version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "2.0.0";

    public string? SelectedDirectory { get; private set; }

    public SettingsDialog(Window owner, string currentDirectory)
    {
        _languageInitializing = true;
        _themeInitializing = true;
        InitializeComponent();

        Owner = owner;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        PathText.Text = currentDirectory;

        var current = Localization.NormalizeSetting(Localization.SettingCode);
        LangSystem.IsChecked = current == Localization.SystemCode;
        LangZh.IsChecked = current == Localization.ChineseCode;
        LangEn.IsChecked = current == Localization.EnglishCode;
        _languageInitializing = false;

        var currentTheme = ThemeManager.SettingCode;
        ThemeLightOption.IsChecked = currentTheme == ThemeManager.LightCode;
        ThemeDarkOption.IsChecked = currentTheme == ThemeManager.DarkCode;
        ThemeSystemOption.IsChecked = currentTheme == ThemeManager.SystemCode;
        ThemeRedOption.IsChecked = currentTheme == ThemeManager.ChinaRedCode;
        ThemeImageOption.IsChecked = currentTheme == ThemeManager.ImageCode;
        _themeInitializing = false;

        if (AppPaths.IsOverridden)
        {
            ChangeButton.IsEnabled = false;
            HintText.Text = Localization.T("EnvOverrideHint");
        }

        RefreshLocalizedText();
        Localization.LanguageChanged += SettingsDialog_LanguageChanged;
        Closed += (_, _) => Localization.LanguageChanged -= SettingsDialog_LanguageChanged;
    }

    private void SettingsDialog_LanguageChanged(object? sender, EventArgs e) => RefreshLocalizedText();

    private void RefreshLocalizedText()
    {
        VersionText.Text = Localization.F("SettingsVersion", _version);
        if (AppPaths.IsOverridden)
            HintText.Text = Localization.T("EnvOverrideHint");
        RefreshThemeImageText();
    }

    private void RefreshThemeImageText()
    {
        var imageFile = ThemeManager.ThemeImageFile;
        var hasImage = ThemeManager.WallpaperFileExists(imageFile);
        var labelKey = !hasImage
            ? "ThemePickImage"
            : ThemeManager.SettingCode == ThemeManager.ImageCode
                ? "ThemeChangeImage"
                : "ThemeImage";
        var label = Localization.T(labelKey);
        ThemeImageOptionText.Text = label;
        ThemeImageOption.ToolTip = label;
        ThemeImageMissingText.Visibility =
            ThemeManager.SettingCode == ThemeManager.ImageCode && !ThemeManager.IsImageTheme
                ? Visibility.Visible
                : Visibility.Collapsed;
    }

    private void Theme_Checked(object sender, RoutedEventArgs e)
    {
        if (_themeInitializing) return;
        if (sender is not RadioButton { Tag: string code }) return;

        var target = ThemeManager.NormalizeSetting(code);
        if (target == ThemeManager.SettingCode)
        {
            RefreshThemeImageText();
            return;
        }

        AppSettings.SaveTheme(target);
        ThemeManager.ApplySetting(target);
        RefreshThemeImageText();
    }

    private void ThemeImageOption_Click(object sender, RoutedEventArgs e)
    {
        if (_themeInitializing) return;

        var imageFile = ThemeManager.ThemeImageFile;
        if (!ThemeManager.WallpaperFileExists(imageFile))
        {
            if (!TryPickThemeImage())
                RevertThemeSelection();
            return;
        }

        // 已处于图片主题时再次点击，直接更换图片；从其他主题切回来则复用已选图片。
        if (ThemeManager.SettingCode == ThemeManager.ImageCode)
        {
            TryPickThemeImage();
            return;
        }

        AppSettings.SaveTheme(ThemeManager.ImageCode);
        ThemeManager.ApplySetting(ThemeManager.ImageCode, imageFile);
        RefreshThemeImageText();
    }

    private void RevertThemeSelection()
    {
        _themeInitializing = true;
        var code = ThemeManager.SettingCode;
        if (code == ThemeManager.ImageCode && !ThemeManager.IsImageTheme && !ThemeManager.WallpaperFileExists(ThemeManager.ThemeImageFile))
            code = ThemeManager.LightCode;
        ThemeLightOption.IsChecked = code == ThemeManager.LightCode;
        ThemeDarkOption.IsChecked = code == ThemeManager.DarkCode;
        ThemeSystemOption.IsChecked = code == ThemeManager.SystemCode;
        ThemeRedOption.IsChecked = code == ThemeManager.ChinaRedCode;
        ThemeImageOption.IsChecked = code == ThemeManager.ImageCode;
        _themeInitializing = false;
        RefreshThemeImageText();
    }

    private bool TryPickThemeImage()
    {
        var dialog = new OpenFileDialog
        {
            Title = Localization.T("ThemePickImage"),
            Filter = Localization.T("FilterImages"),
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true) return false;

        var targetAspect = Owner is Window owner && owner.ActualWidth > 0 && owner.ActualHeight > 0
            ? owner.ActualWidth / owner.ActualHeight
            : 1260.0 / 820.0;
        WallpaperCropDialog cropDialog;
        try
        {
            cropDialog = new WallpaperCropDialog(dialog.FileName, targetAspect);
        }
        catch
        {
            ConfirmDialog.Info(this, Localization.T("ThemeImageFailedTitle"), Localization.T("ThemeImageFailedMsg"));
            return false;
        }
        cropDialog.Owner = this;
        if (cropDialog.ShowDialog() != true) return false;

        if (!ThemeManager.TryImportWallpaper(dialog.FileName, ToThemeCrop(cropDialog.CropRect), out var fileName) ||
            string.IsNullOrWhiteSpace(fileName))
        {
            ConfirmDialog.Info(this, Localization.T("ThemeImageFailedTitle"), Localization.T("ThemeImageFailedMsg"));
            return false;
        }

        AppSettings.SaveThemeImage(fileName);
        AppSettings.SaveTheme(ThemeManager.ImageCode);

        _themeInitializing = true;
        ThemeLightOption.IsChecked = false;
        ThemeDarkOption.IsChecked = false;
        ThemeSystemOption.IsChecked = false;
        ThemeRedOption.IsChecked = false;
        ThemeImageOption.IsChecked = true;
        _themeInitializing = false;

        ThemeManager.ApplySetting(ThemeManager.ImageCode, fileName);
        RefreshThemeImageText();
        return true;
    }

    private static ThemeManager.WallpaperCrop ToThemeCrop(Rect rect) =>
        new(rect.X, rect.Y, rect.Width, rect.Height);

    private void Language_Checked(object sender, RoutedEventArgs e)
    {
        if (_languageInitializing) return;
        if (sender is not RadioButton { Tag: string code }) return;

        var target = Localization.NormalizeSetting(code);
        if (target == Localization.SettingCode) return;

        AppSettings.SaveLanguage(target);
        Localization.ApplySetting(target);
    }

    private void Change_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = Localization.T("PickDataFolderTitle"),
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