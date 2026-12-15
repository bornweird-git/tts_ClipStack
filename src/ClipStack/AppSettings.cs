using System.Text.Json;

namespace ClipStack;

public sealed class AppSettings
{
    public const int MinItems = 1;
    public const int MaxItemsLimit = 1000;

    /// <summary>How many copies to keep. Pinned items are extra and never count toward this.</summary>
    public int MaxItems { get; set; } = 50;

    /// <summary>Keep history on disk between launches. Off = memory only, gone when the app quits.</summary>
    public bool SaveHistory { get; set; } = true;

    /// <summary>Skip copies that password managers mark as concealed or transient.</summary>
    public bool SkipConcealed { get; set; } = true;

    /// <summary>After choosing an item, paste it into the app that was in front.</summary>
    public bool AutoPaste { get; set; }

    public bool HotkeyEnabled { get; set; } = true;

    /// <summary>The letter used with Cmd+Shift (macOS) or Ctrl+Shift (Windows).</summary>
    public string HotkeyLetter { get; set; } = "V";

    public bool LaunchAtLogin { get; set; }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(AppPaths.SettingsFile))
            {
                var s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(AppPaths.SettingsFile), Json);
                if (s is not null)
                    return s.Normalized();
            }
        }
        catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
        {
            // A corrupt settings file falls back to defaults rather than stopping the app.
        }
        return new AppSettings();
    }

    public void Save()
    {
        try { AppPaths.WriteAtomic(AppPaths.SettingsFile, JsonSerializer.Serialize(Normalized(), Json)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private AppSettings Normalized()
    {
        MaxItems = Math.Clamp(MaxItems, MinItems, MaxItemsLimit);
        if (string.IsNullOrEmpty(HotkeyLetter) || HotkeyLetter.Length != 1 || !char.IsAsciiLetter(HotkeyLetter[0]))
            HotkeyLetter = "V";
        HotkeyLetter = HotkeyLetter.ToUpperInvariant();
        return this;
    }
}
