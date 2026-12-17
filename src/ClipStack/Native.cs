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

    /// <summary>True while Shift, Ctrl, Alt/Option or ⌘/Windows is held down on the physical keyboard.</summary>
    public static bool ModifierKeysDown()
    {
        try
        {
            if (OperatingSystem.IsMacOS()) return Mac.ModifierKeysDown();
            if (OperatingSystem.IsWindows()) return Win.ModifierKeysDown();
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        return false;
    }

    /// <summary>
    /// Where the mouse pointer is, or null if unknown. macOS: points, origin at the top left of the main
    /// display. Windows: pixels on the virtual desktop.
    /// </summary>
    public static (double X, double Y)? CursorPosition()
    {
        try
        {
            if (OperatingSystem.IsMacOS()) return Mac.CursorPosition();
            if (OperatingSystem.IsWindows()) return Win.CursorPosition();
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { }
        return null;
    }

    private static partial class Mac
    {
        private const string ObjC = "/usr/lib/libobjc.A.dylib";
        private const string CoreGraphics = "/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics";
        private const string CoreFoundation = "/System/Library/Frameworks/CoreFoundation.framework/CoreFoundation";

        [StructLayout(LayoutKind.Sequential)]
        private struct CGPoint { public double X, Y; }

        [LibraryImport(CoreGraphics)]
        private static partial ulong CGEventSourceFlagsState(int stateId);

        [LibraryImport(CoreGraphics)]
        private static partial nint CGEventCreate(nint source);

        [LibraryImport(CoreGraphics)]
        private static partial CGPoint CGEventGetLocation(nint evt);

        [LibraryImport(CoreFoundation)]
        private static partial void CFRelease(nint obj);

        private const int HidSystemState = 1;
        private const ulong ShiftCtrlOptCmd = 0x20000 | 0x40000 | 0x80000 | 0x100000;

        public static bool ModifierKeysDown() => (CGEventSourceFlagsState(HidSystemState) & ShiftCtrlOptCmd) != 0;

        public static (double, double)? CursorPosition()
        {
            nint evt = CGEventCreate(0);
            if (evt == 0) return null;
            try
            {
                var p = CGEventGetLocation(evt);
                return (p.X, p.Y);
            }
            finally { CFRelease(evt); }
        }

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

        [LibraryImport("user32.dll")]
        private static partial short GetAsyncKeyState(int vKey);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        [LibraryImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static partial bool GetCursorPos(out POINT point);

        // VK_SHIFT, VK_CONTROL, VK_MENU (Alt), VK_LWIN, VK_RWIN
        private static readonly int[] Modifiers = [0x10, 0x11, 0x12, 0x5B, 0x5C];

        public static bool ModifierKeysDown() => Modifiers.Any(vk => (GetAsyncKeyState(vk) & 0x8000) != 0);

        public static (double, double)? CursorPosition() =>
            GetCursorPos(out var p) ? (p.X, p.Y) : null;
    }
}
