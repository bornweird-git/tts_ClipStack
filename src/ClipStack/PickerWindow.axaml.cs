using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace ClipStack;

/// <summary>The searchable history list shown by the hotkey or the tray menu.</summary>
public partial class PickerWindow : Window
{
    private readonly App _app = null!;
    private readonly ObservableCollection<ClipItem> _visible = new();
    private static readonly KeyModifiers Primary = OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control;

    public PickerWindow() => InitializeComponent(); // for the XAML previewer

    public PickerWindow(App app) : this()
    {
        _app = app;
        List.ItemsSource = _visible;
        Search.TextChanged += (_, _) => Refresh();
        List.DoubleTapped += async (_, _) => await ChooseAsync(List.SelectedItem as ClipItem);
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        Deactivated += (_, _) => { if (IsVisible) Dismiss(); };
        app.History.Changed += () => { if (IsVisible) Refresh(); };

        string mod = OperatingSystem.IsMacOS() ? "⌘" : "Ctrl+";
        Hints.Text = $"↵ copy · {mod}1–9 quick copy · {mod}P pin · {mod}⌫ delete · esc close";
    }

    public void ShowPicker()
    {
        if (IsVisible)
        {
            Dismiss();
            return;
        }
        Search.Text = "";
        Refresh();
        CenterOnScreen();
        Show();
        Activate();
        Search.Focus();
    }

    private void CenterOnScreen()
    {
        var screen = Screens.ScreenFromWindow(this) ?? Screens.Primary;
        if (screen is null) return;
        var area = screen.WorkingArea;
        double scale = screen.Scaling;
        int w = (int)(Width * scale), h = (int)(Height * scale);
        Position = new PixelPoint(area.X + (area.Width - w) / 2, area.Y + Math.Max(0, (area.Height - h) / 3));
    }

    private void Refresh()
    {
        string query = Search.Text?.Trim() ?? "";
        var selected = List.SelectedItem as ClipItem;

        var matches = _app.History.Items
            .Where(i => query.Length == 0 || i.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(i => i.Pinned) // stable: keeps newest-first within each group
            .ToList();

        _visible.Clear();
        foreach (var item in matches) _visible.Add(item);

        int total = _app.History.Items.Count;
        Count.Text = query.Length == 0 ? $"{total} / {_app.Settings.MaxItems}" : $"{matches.Count} of {total}";
        Empty.Text = total == 0 ? "Nothing here yet.\nCopy some text and it will show up here." : "No matches.";
        Empty.IsVisible = matches.Count == 0;

        List.SelectedItem = selected is not null && matches.Contains(selected) ? selected : matches.FirstOrDefault();
        if (List.SelectedItem is not null) List.ScrollIntoView(List.SelectedItem);
    }

    private async void OnKeyDown(object? sender, KeyEventArgs e)
    {
        var item = List.SelectedItem as ClipItem;
        bool primary = e.KeyModifiers.HasFlag(Primary);

        switch (e.Key)
        {
            case Key.Escape:
                Dismiss();
                break;
            case Key.Enter:
                await ChooseAsync(item);
                break;
            case Key.Down:
            case Key.Up:
                Move(e.Key == Key.Down ? 1 : -1);
                break;
            case Key.P when primary && item is not null:
                _app.History.TogglePin(item);
                break;
            case Key.Back or Key.Delete when primary && item is not null:
                int index = List.SelectedIndex;
                _app.History.Remove(item);
                if (_visible.Count > 0) List.SelectedIndex = Math.Min(index, _visible.Count - 1);
                break;
            case >= Key.D1 and <= Key.D9 when primary:
                int n = e.Key - Key.D1;
                if (n < _visible.Count) await ChooseAsync(_visible[n]);
                break;
            default:
                return; // let the search box have it
        }
        e.Handled = true;
    }

    private void Move(int delta)
    {
        if (_visible.Count == 0) return;
        List.SelectedIndex = Math.Clamp(List.SelectedIndex + delta, 0, _visible.Count - 1);
        List.ScrollIntoView(List.SelectedIndex);
    }

    private async Task ChooseAsync(ClipItem? item)
    {
        if (item is null) return;
        await Clipboard!.SetTextAsync(item.Text);
        _app.History.Add(item.Text);
        Dismiss();

        if (_app.Settings.AutoPaste && HotkeyService.HasPermission())
        {
            await Task.Delay(150); // give the previous app a moment to take focus back
            HotkeyService.SimulatePaste();
        }
    }

    private void Dismiss()
    {
        Hide();
        if (!_app.SettingsOpen)
            Native.ReturnFocusToPreviousApp();
    }
}
