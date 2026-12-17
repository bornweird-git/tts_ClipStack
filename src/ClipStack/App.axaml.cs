using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform;

namespace ClipStack;

public partial class App : Application
{
    private const int RecentInMenu = 10;

    private ClipboardWatcher _watcher = null!;
    private PickerWindow _picker = null!;
    private SettingsWindow? _settingsWindow;
    private HelpWindow? _helpWindow;
    private NativeMenu _recentMenu = null!;
    private NativeMenuItem _showItem = null!;
    private NativeMenuItem _pauseItem = null!;

    public AppSettings Settings { get; private set; } = null!;
    public HistoryStore History { get; private set; } = null!;
    public HotkeyService Hotkey { get; private set; } = null!;

    /// <summary>True while Settings or Help is open, so closing the history doesn't hide them.</summary>
    public bool SettingsOpen => _settingsWindow is { IsVisible: true } || _helpWindow is { IsVisible: true };

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.ShutdownMode = ShutdownMode.OnExplicitShutdown;
#if DEBUG
            if (desktop.Args?.Contains("--print-screens") == true)
            {
                // Prints how the screens and the pointer are reported, then quits without touching history.
                var probe = new Window();
                foreach (var sc in probe.Screens.All)
                    Console.WriteLine($"screen bounds={sc.Bounds} work={sc.WorkingArea} scale={sc.Scaling} primary={sc.IsPrimary}");
                Console.WriteLine($"cursor={Native.CursorPosition()}");
                Environment.Exit(0);
            }
#endif

            Settings = AppSettings.Load();
            History = new HistoryStore(Settings);
            History.Load();

            _picker = new PickerWindow(this);

            _watcher = new ClipboardWatcher(_picker.Clipboard!, Settings);
            _watcher.Copied += History.Add;
            _watcher.Start();

            Hotkey = new HotkeyService(ShowPicker);
            Hotkey.StatusChanged += UpdateShowItem;

            BuildTray();
            History.Changed += RebuildRecentMenu;
            RebuildRecentMenu();

            Hotkey.Apply(Settings);
            if (Settings.LaunchAtLogin)
                LoginItem.Set(true); // refresh the path in case the app was moved

            // Handy when testing: open a window right away instead of waiting for the hotkey.
            if (desktop.Args?.Contains("--show-history") == true) Avalonia.Threading.Dispatcher.UIThread.Post(ShowPicker);
            if (desktop.Args?.Contains("--show-settings") == true) Avalonia.Threading.Dispatcher.UIThread.Post(ShowSettings);
            if (desktop.Args?.Contains("--show-help") == true) Avalonia.Threading.Dispatcher.UIThread.Post(ShowHelp);

#if DEBUG
            int snap = Array.IndexOf(desktop.Args ?? [], "--snapshot");
            if (snap >= 0 && snap + 1 < desktop.Args!.Length)
                DebugSnapshot.Schedule(desktop.Args[snap + 1], () => desktop.Windows, () => desktop.Shutdown());
#endif

            desktop.Exit += (_, _) =>
            {
                History.Save();
                Hotkey.Dispose();
            };
        }
        base.OnFrameworkInitializationCompleted();
    }

    public void ShowPicker() => _picker.ShowPicker();

    public void ShowSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(this);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    public void ShowHelp()
    {
        if (_helpWindow is null)
        {
            _helpWindow = new HelpWindow(this);
            _helpWindow.Closed += (_, _) => _helpWindow = null;
        }
        _helpWindow.Show();
        _helpWindow.Activate();
    }

    /// <summary>Called by the settings window after any change.</summary>
    public void ApplySettings()
    {
        Settings.Save();
        History.ApplySettings();
        Hotkey.Apply(Settings);
        LoginItem.Set(Settings.LaunchAtLogin);
        UpdateShowItem();
    }

    private void BuildTray()
    {
        _showItem = new NativeMenuItem();
        _showItem.Click += (_, _) => ShowPicker();
        UpdateShowItem();

        _recentMenu = new NativeMenu();

        _pauseItem = new NativeMenuItem("Pause Recording") { ToggleType = NativeMenuItemToggleType.CheckBox };
        _pauseItem.Click += (_, _) =>
        {
            _watcher.Paused = !_watcher.Paused;
            _pauseItem.IsChecked = _watcher.Paused;
        };

        var clear = new NativeMenuItem("Clear History (keeps pinned)");
        clear.Click += (_, _) => History.ClearUnpinned();

        var settings = new NativeMenuItem("Settings…");
        settings.Click += (_, _) => ShowSettings();

        var help = new NativeMenuItem("Help");
        help.Click += (_, _) => ShowHelp();

        var quit = new NativeMenuItem("Quit ClipStack");
        quit.Click += (_, _) => (ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.Shutdown();

        var menu = new NativeMenu
        {
            _showItem,
            new NativeMenuItem("Recent") { Menu = _recentMenu },
            new NativeMenuItemSeparator(),
            _pauseItem,
            clear,
            settings,
            help,
            new NativeMenuItemSeparator(),
            quit,
        };

        // macOS draws a black "template" glyph in the menu bar and recolors it for light/dark mode.
        string iconFile = OperatingSystem.IsMacOS() ? "tray-template.png" : "tray.png";
        var tray = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri($"avares://ClipStack/Assets/{iconFile}"))),
            ToolTipText = "ClipStack",
            Menu = menu,
            IsVisible = true,
        };
        if (OperatingSystem.IsMacOS())
            MacOSProperties.SetIsTemplateIcon(tray, true);
        tray.Clicked += (_, _) => ShowPicker(); // Windows: left click opens the history

        TrayIcon.SetIcons(this, new TrayIcons { tray });
    }

    private void UpdateShowItem()
    {
        if (_showItem is null) return;
        _showItem.Header = Hotkey?.Status == HotkeyStatus.Running
            ? $"Show History    {HotkeyService.Describe(Settings.HotkeyLetter)}"
            : "Show History";
    }

    private void RebuildRecentMenu()
    {
        _recentMenu.Items.Clear();
        var recent = History.Items.Take(RecentInMenu).ToList();
        if (recent.Count == 0)
        {
            _recentMenu.Items.Add(new NativeMenuItem("(empty)") { IsEnabled = false });
            return;
        }
        foreach (var item in recent)
        {
            string label = item.Preview.Length > 50 ? item.Preview[..50] + "…" : item.Preview;
            // Menus treat "_" as an access-key marker and drop it; "__" shows one underscore.
            var entry = new NativeMenuItem((item.Pinned ? "📌 " : "") + label.Replace("_", "__"));
            entry.Click += async (_, _) =>
            {
                await _picker.Clipboard!.SetTextAsync(item.Text);
                History.Add(item.Text);
            };
            _recentMenu.Items.Add(entry);
        }
    }
}
