using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;

namespace ClipStack;

/// <summary>A short guide to the keys and the things people get stuck on. The README is the full guide.</summary>
public partial class HelpWindow : Window
{
    public const string GuideUrl = "https://github.com/bornweird-git/tts_ClipStack#readme";

    public HelpWindow() => InitializeComponent(); // for the XAML previewer

    public HelpWindow(App app) : this()
    {
        bool mac = OperatingSystem.IsMacOS();
        string m = mac ? "⌘" : "Ctrl+";
        string shortcut = app.Settings.HotkeyEnabled
            ? HotkeyService.Describe(app.Settings.HotkeyLetter)
            : "the shortcut (turned off in Settings)";

        Heading("Open the history");
        Para(mac
            ? $"Press {shortcut}, or choose Show History from the ClipStack icon in the menu bar. "
              + "The list opens on the screen the mouse pointer is on."
            : $"Press {shortcut}, or click the ClipStack icon in the system tray. "
              + "The list opens on the screen the mouse pointer is on.");

        Heading("In the history");
        Keys(
            ("Type", "Search"),
            ("↑ ↓", "Select an item"),
            (mac ? "↵" : "Enter", "Copy it (and paste it, if that's on in Settings)"),
            ($"{m}T", $"Type it key by key (up to {KeyTyper.MaxLength} characters)"),
            ($"{m}1 … {m}9", "Copy item 1 to 9"),
            ($"{m}P", "Pin or unpin: pinned items stay at the top and are never removed"),
            (mac ? "⌘⌫" : "Ctrl+Delete", "Delete the item"),
            ($"{m}/", "This help"),
            (mac ? "esc" : "Esc", "Close"));

        Heading("When paste doesn't work");
        Para($"Some places, such as a remote desktop (RDP) session, don't accept paste. Select the item and press "
             + $"{m}T: ClipStack types it for you. The other computer needs a US keyboard layout and Caps Lock "
             + "must be off. A line break is typed as Enter.");

        if (mac)
        {
            Heading($"{shortcut} pastes instead of opening the history");
            Para("macOS hasn't allowed ClipStack yet. Open System Settings › Privacy & Security › Accessibility "
                 + "and turn ClipStack on. If it's already on, select it, remove it with −, then add it again: "
                 + "macOS treats each new version as a different app. ClipStack notices within a few seconds.");
        }

        Heading("Your history");
        Para("ClipStack keeps text only, up to the number of copies set in Settings. Copies that password managers "
             + "mark as private aren't recorded. Pause Recording in the "
             + (mac ? "menu bar" : "tray") + " menu stops recording for a while. "
             + $"Files: {AppPaths.DataDir}");

        VersionText.Text = $"ClipStack {AppVersion.Current}";
        FullGuide.Click += (_, _) => SettingsWindow.Open(GuideUrl);
        VersionHistory.Click += (_, _) => SettingsWindow.Open(AppVersion.HistoryUrl);
    }

    private void Heading(string text) => Body.Children.Add(new TextBlock
    {
        Text = text,
        FontWeight = FontWeight.SemiBold,
        Margin = new(0, Body.Children.Count == 0 ? 0 : 10, 0, 0),
    });

    private void Para(string text) => Body.Children.Add(new TextBlock
    {
        Text = text,
        TextWrapping = TextWrapping.Wrap,
        Opacity = 0.85,
    });

    private void Keys(params (string Key, string What)[] rows)
    {
        var grid = new Grid { ColumnDefinitions = new("Auto,*"), RowSpacing = 4, ColumnSpacing = 14 };
        for (int i = 0; i < rows.Length; i++)
        {
            grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            var key = new TextBlock { Text = rows[i].Key, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Top };
            var what = new TextBlock { Text = rows[i].What, TextWrapping = TextWrapping.Wrap, Opacity = 0.85 };
            Grid.SetRow(key, i);
            Grid.SetRow(what, i);
            Grid.SetColumn(what, 1);
            grid.Children.Add(key);
            grid.Children.Add(what);
        }
        Body.Children.Add(grid);
    }
}
