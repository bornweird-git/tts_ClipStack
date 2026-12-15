using Avalonia;

namespace ClipStack;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        // Only one copy may run: a second launch would record every copy twice.
        using var instance = new Mutex(initiallyOwned: true, "ClipStack.SingleInstance", out bool isFirst);
        if (!isFirst)
            return;

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .With(new MacOSPlatformOptions { ShowInDock = false })
            .LogToTrace();
}
