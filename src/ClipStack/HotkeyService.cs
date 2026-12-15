using Avalonia.Threading;
using SharpHook;
using SharpHook.Data;
using SharpHook.Native;

namespace ClipStack;

public enum HotkeyStatus { Off, Running, NeedsPermission, Failed }

/// <summary>
/// The global shortcut (Cmd+Shift+letter on macOS, Ctrl+Shift+letter on Windows) and simulated paste.
/// On macOS both need the Accessibility permission.
/// </summary>
public sealed class HotkeyService : IDisposable
{
    private readonly Action _onHotkey;
    private SimpleGlobalHook? _hook;
    private KeyCode _key = KeyCode.VcV;

    public HotkeyService(Action onHotkey) => _onHotkey = onHotkey;

    public HotkeyStatus Status { get; private set; } = HotkeyStatus.Off;
    public string? Error { get; private set; }

    public event Action? StatusChanged;

    public static string Describe(string letter) =>
        OperatingSystem.IsMacOS() ? $"⌘⇧{letter}" : $"Ctrl+Shift+{letter}";

    /// <summary>True when macOS allows this app to watch and send keystrokes. Always true elsewhere.</summary>
    public static bool HasPermission(bool prompt = false) =>
        !OperatingSystem.IsMacOS() || UioHook.IsAxApiEnabled(prompt);

    public void Apply(AppSettings settings)
    {
        _key = Enum.TryParse<KeyCode>("Vc" + settings.HotkeyLetter, out var k) ? k : KeyCode.VcV;

        if (!settings.HotkeyEnabled)
        {
            Stop();
            SetStatus(HotkeyStatus.Off, null);
            return;
        }
        if (_hook is { IsRunning: true })
            return; // the letter is read on every key press, so no restart is needed

        if (!HasPermission(prompt: true))
        {
            SetStatus(HotkeyStatus.NeedsPermission, null);
            return;
        }

        Stop();
        var hook = new SimpleGlobalHook(GlobalHookType.Keyboard, globalHookProvider: null, runAsyncOnBackgroundThread: true);
        hook.KeyPressed += OnKeyPressed;
        _hook = hook;
        SetStatus(HotkeyStatus.Running, null);

        _ = hook.RunAsync().ContinueWith(t =>
        {
            if (!t.IsFaulted) return;
            var ex = t.Exception?.GetBaseException();
            var status = ex is HookException { Result: UioHookResult.ErrorAxApiDisabled or UioHookResult.ErrorAxApiRevoked }
                ? HotkeyStatus.NeedsPermission
                : HotkeyStatus.Failed;
            Dispatcher.UIThread.Post(() => SetStatus(status, ex?.Message));
        }, TaskScheduler.Default);
    }

    private void OnKeyPressed(object? sender, KeyboardHookEventArgs e)
    {
        if (e.Data.KeyCode != _key) return;
        var mask = e.RawEvent.Mask;
        bool primary = OperatingSystem.IsMacOS() ? mask.HasMeta() : mask.HasCtrl();
        if (!primary || !mask.HasShift() || mask.HasAlt()) return;

        e.SuppressEvent = true; // keep the shortcut from also reaching the app in front
        Dispatcher.UIThread.Post(_onHotkey);
    }

    /// <summary>Sends Cmd+V / Ctrl+V to whatever app has focus.</summary>
    public static void SimulatePaste()
    {
        var modifier = OperatingSystem.IsMacOS() ? KeyCode.VcLeftMeta : KeyCode.VcLeftControl;
        new EventSimulator().Sequence()
            .AddKeyPress(modifier)
            .AddKeyPress(KeyCode.VcV)
            .AddKeyRelease(KeyCode.VcV)
            .AddKeyRelease(modifier)
            .Simulate();
    }

    private void SetStatus(HotkeyStatus status, string? error)
    {
        Status = status;
        Error = error;
        StatusChanged?.Invoke();
    }

    private void Stop()
    {
        if (_hook is null) return;
        _hook.KeyPressed -= OnKeyPressed;
        try { _hook.Dispose(); } catch (HookException) { }
        _hook = null;
    }

    public void Dispose() => Stop();
}
