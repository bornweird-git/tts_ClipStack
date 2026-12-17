using System.Diagnostics;
using Avalonia.Controls;

namespace ClipStack;

/// <summary>Settings take effect as soon as they are changed.</summary>
public partial class SettingsWindow : Window
{
    private readonly App _app = null!;
    private bool _loading;

    public SettingsWindow() => InitializeComponent(); // for the XAML previewer

    public SettingsWindow(App app) : this()
    {
        _app = app;
        var s = app.Settings;

        _loading = true;
        MaxItems.Value = s.MaxItems;
        SaveHistory.IsChecked = s.SaveHistory;
        SkipConcealed.IsChecked = s.SkipConcealed;
        HotkeyEnabled.IsChecked = s.HotkeyEnabled;
        HotkeyPrefix.Text = OperatingSystem.IsMacOS() ? "⌘ ⇧ +" : "Ctrl + Shift +";
        HotkeyLetter.ItemsSource = Enumerable.Range('A', 26).Select(c => ((char)c).ToString()).ToList();
        HotkeyLetter.SelectedItem = s.HotkeyLetter;
        string mod = OperatingSystem.IsMacOS() ? "⌘" : "Ctrl+";
        PickerKeys.Text = $"In the history, ↵ copies the selected item and {mod}T types it key by key, for remote "
            + $"desktop and other places paste doesn't work (up to {KeyTyper.MaxLength} characters).";
        VersionText.Text = $"ClipStack {AppVersion.Current}";
        WhatsNew.Click += (_, _) => Open(AppVersion.HistoryUrl);
        Help.Click += (_, _) => app.ShowHelp();
        AutoPaste.IsChecked = s.AutoPaste;
        LaunchAtLogin.IsChecked = s.LaunchAtLogin;
        DataPath.Text = AppPaths.DataDir;
        _loading = false;

        MaxItems.ValueChanged += (_, _) => Changed();
        foreach (var box in new[] { SaveHistory, SkipConcealed, HotkeyEnabled, AutoPaste, LaunchAtLogin })
            box.IsCheckedChanged += (_, _) => Changed();
        HotkeyLetter.SelectionChanged += (_, _) => Changed();

        OpenPermissions.IsVisible = OperatingSystem.IsMacOS();
        OpenPermissions.Click += (_, _) =>
            Open("x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility");
        RetryHotkey.Click += (_, _) => app.Hotkey.Apply(app.Settings);
        OpenFolder.Click += (_, _) => Open(AppPaths.DataDir);

        app.Hotkey.StatusChanged += ShowHotkeyStatus;
        Closed += (_, _) => app.Hotkey.StatusChanged -= ShowHotkeyStatus;
        ShowHotkeyStatus();
    }

    private void Changed()
    {
        if (_loading) return;
        var s = _app.Settings;
        s.MaxItems = (int)Math.Clamp(MaxItems.Value ?? s.MaxItems, AppSettings.MinItems, AppSettings.MaxItemsLimit);
        s.SaveHistory = SaveHistory.IsChecked == true;
        s.SkipConcealed = SkipConcealed.IsChecked == true;
        s.HotkeyEnabled = HotkeyEnabled.IsChecked == true;
        s.HotkeyLetter = HotkeyLetter.SelectedItem as string ?? "V";
        s.AutoPaste = AutoPaste.IsChecked == true;
        s.LaunchAtLogin = LaunchAtLogin.IsChecked == true;
        _app.ApplySettings();
    }

    private void ShowHotkeyStatus()
    {
        var hotkey = _app.Hotkey;
        bool needsPermission = hotkey.Status == HotkeyStatus.NeedsPermission
            || (AutoPaste.IsChecked == true && !HotkeyService.HasPermission());
        PermissionPanel.IsVisible = needsPermission || hotkey.Status == HotkeyStatus.Failed;
        HotkeyStatusText.Text = hotkey.Status == HotkeyStatus.Failed
            ? $"The shortcut could not start: {hotkey.Error}"
            : "macOS needs to allow ClipStack under Privacy & Security › Accessibility for the shortcut, "
              + "typing and automatic paste. Turn ClipStack on there and it starts working within a few seconds. "
              + "If it's already on, select it, remove it with −, then add it again: macOS treats each new "
              + "version as a different app.";
    }

    internal static void Open(string target)
    {
        try { Process.Start(new ProcessStartInfo(target) { UseShellExecute = true }); }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }
    }
}
