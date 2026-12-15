using System.Runtime.InteropServices;

namespace ClipStack;

/// <summary>Small platform calls Avalonia does not expose.</summary>
internal static partial class Native
{
    /// <summary>
    /// A number that changes every time anything is copied, or null where the platform has none.
    /// Checking it is far cheaper than reading the clipboard on every poll.
    /// </summary>
    public static long? ClipboardChangeCount()
    {
        try
        {
            if (OperatingSystem.IsMacOS()) return Mac.PasteboardChangeCount();
            if (OperatingSystem.IsWindows()) return Win.GetClipboardSequenceNumber();
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        return null;
    }

    /// <summary>
    /// macOS: hides the app so the app that was in front gets focus back (and receives the paste).
    /// Windows does this by itself when the window hides.
    /// </summary>
    public static void ReturnFocusToPreviousApp()
    {
        if (!OperatingSystem.IsMacOS()) return;
        try { Mac.HideApp(); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
    }

    private static partial class Mac
    {
        private const string ObjC = "/usr/lib/libobjc.A.dylib";

        [LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)]
        private static partial nint objc_getClass(string name);

        [LibraryImport(ObjC, StringMarshalling = StringMarshalling.Utf8)]
        private static partial nint sel_registerName(string name);

        [LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
        private static partial nint Send(nint receiver, nint selector);

        [LibraryImport(ObjC, EntryPoint = "objc_msgSend")]
        private static partial void Send(nint receiver, nint selector, nint arg);

        private static nint _pasteboard;

        public static long PasteboardChangeCount()
        {
            if (_pasteboard == 0)
                _pasteboard = Send(objc_getClass("NSPasteboard"), sel_registerName("generalPasteboard"));
            return Send(_pasteboard, sel_registerName("changeCount"));
        }

        public static void HideApp()
        {
            nint app = Send(objc_getClass("NSApplication"), sel_registerName("sharedApplication"));
            Send(app, sel_registerName("hide:"), 0);
        }
    }

    private static partial class Win
    {
        [LibraryImport("user32.dll")]
        public static partial uint GetClipboardSequenceNumber();
    }
}
