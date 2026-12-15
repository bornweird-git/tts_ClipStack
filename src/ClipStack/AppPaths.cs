namespace ClipStack;

/// <summary>Where ClipStack keeps its files on each platform.</summary>
internal static class AppPaths
{
    public static string DataDir { get; } = Resolve();
    public static string SettingsFile => Path.Combine(DataDir, "settings.json");
    public static string HistoryFile => Path.Combine(DataDir, "history.json");

    private static string Resolve()
    {
        string root = OperatingSystem.IsMacOS()
            ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support")
            : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); // %APPDATA% on Windows, ~/.config elsewhere
        string dir = Path.Combine(root, "ClipStack");
        Directory.CreateDirectory(dir);
        return dir;
    }

    /// <summary>Writes through a temp file so a crash mid-write never leaves a half-written file.</summary>
    public static void WriteAtomic(string path, string contents)
    {
        string tmp = path + ".tmp";
        File.WriteAllText(tmp, contents);
        File.Move(tmp, path, overwrite: true);
    }
}
