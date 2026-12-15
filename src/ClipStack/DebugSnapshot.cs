#if DEBUG
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;

namespace ClipStack;

/// <summary>Debug builds only: `--snapshot DIR` renders open windows to PNG files, then quits.</summary>
internal static class DebugSnapshot
{
    public static void Schedule(string dir, Func<IEnumerable<Window>> windows, Action quit)
    {
        DispatcherTimer.RunOnce(() =>
        {
            Directory.CreateDirectory(dir);
            foreach (var w in windows())
            {
                if (!w.IsVisible || w.Content is not Visual root) continue;
                var size = new PixelSize((int)w.Bounds.Width * 2, (int)w.Bounds.Height * 2);
                using var bmp = new RenderTargetBitmap(size, new Vector(192, 192));
                bmp.Render(root);
                bmp.Save(Path.Combine(dir, w.GetType().Name + ".png"));
            }
            quit();
        }, TimeSpan.FromSeconds(2));
    }
}
#endif
