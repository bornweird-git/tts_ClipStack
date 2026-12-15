using System.Security;

namespace ClipStack;

/// <summary>Starts ClipStack when the user logs in: a LaunchAgent on macOS, the Run key on Windows.</summary>
internal static class LoginItem
{
    private const string Label = "app.clipstack";

    public static void Set(bool enabled)
    {
        string? exe = Environment.ProcessPath;
        if (exe is null) return;
        try
        {
            if (OperatingSystem.IsMacOS()) SetMac(enabled, exe);
            else if (OperatingSystem.IsWindows()) SetWindows(enabled, exe);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException) { }
    }

    private static void SetMac(bool enabled, string exe)
    {
        string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "LaunchAgents");
        string plist = Path.Combine(dir, Label + ".plist");
        if (!enabled)
        {
            File.Delete(plist);
            return;
        }
        Directory.CreateDirectory(dir);
        File.WriteAllText(plist, $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
              <key>Label</key><string>{Label}</string>
              <key>ProgramArguments</key><array><string>{SecurityElement.Escape(exe)}</string></array>
              <key>RunAtLoad</key><true/>
              <key>ProcessType</key><string>Interactive</string>
            </dict>
            </plist>
            """);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static void SetWindows(bool enabled, string exe)
    {
        using var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", writable: true);
        if (key is null) return;
        if (enabled) key.SetValue("ClipStack", $"\"{exe}\"");
        else key.DeleteValue("ClipStack", throwOnMissingValue: false);
    }
}
