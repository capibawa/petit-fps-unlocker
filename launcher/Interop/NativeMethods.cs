using System.Runtime.InteropServices;

namespace PetitFpsUnlocker.Interop;

/// <summary>The handful of Win32 calls .NET has no managed equivalent for.</summary>
internal static partial class NativeMethods
{
    public const int WH_GETMESSAGE = 3;
    public const uint WM_NULL = 0;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    private delegate bool EnumWindowsProc(nint hwnd, nint lParam);

    [LibraryImport("user32.dll", SetLastError = true)]
    public static partial nint SetWindowsHookExW(int idHook, nint lpfn, nint hmod, uint dwThreadId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool UnhookWindowsHookEx(nint hhk);

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool PostThreadMessageW(uint idThread, uint msg, nint wParam, nint lParam);

    [LibraryImport("user32.dll")]
    public static partial uint GetWindowThreadProcessId(nint hwnd, out uint processId);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool IsWindowVisible(nint hwnd);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int GetClassName(nint hwnd, char* className, int maxCount);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    /// <summary>Makes a font in memory available to GDI, for this process only.</summary>
    [LibraryImport("gdi32.dll")]
    public static partial nint AddFontMemResourceEx(nint font, uint size, nint reserved, out uint fontCount);

    public const uint DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    public const uint DWMWA_BORDER_COLOR = 34;
    public const uint DWMWA_CAPTION_COLOR = 35;
    public const uint DWMWA_TEXT_COLOR = 36;
    public const int DWMWCP_DONOTROUND = 1;
    public const int DWMWCP_ROUND = 2;

    /// <summary>Sets a 32-bit window attribute. Windows 10 lacks the ones above and fails harmlessly.</summary>
    [LibraryImport("dwmapi.dll")]
    public static partial int DwmSetWindowAttribute(nint hwnd, uint attribute, in int value, uint size);

    [StructLayout(LayoutKind.Sequential)]
    public struct RECT
    {
        public int Left, Top, Right, Bottom;

        public readonly Rectangle ToRectangle() => Rectangle.FromLTRB(Left, Top, Right, Bottom);
    }

    [StructLayout(LayoutKind.Sequential)]
    public unsafe struct PAINTSTRUCT
    {
        public nint hdc;
        public int fErase;
        public RECT rcPaint;
        public int fRestore;
        public int fIncUpdate;
        public fixed byte rgbReserved[32];
    }

    [LibraryImport("user32.dll")]
    public static partial nint BeginPaint(nint hwnd, out PAINTSTRUCT paint);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool EndPaint(nint hwnd, in PAINTSTRUCT paint);

    [StructLayout(LayoutKind.Sequential)]
    public struct COMBOBOXINFO
    {
        public int cbSize;
        public RECT rcItem;   // the selected item, or an editable drop-down's text box
        public RECT rcButton; // the arrow button
        public int stateButton;
        public nint hwndCombo;
        public nint hwndItem;
        public nint hwndList;
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool GetComboBoxInfo(nint hwnd, ref COMBOBOXINFO info);

    private const int GCL_STYLE = -26;
    private const nint CS_DROPSHADOW = 0x20000;

    [LibraryImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
    private static partial nint GetClassLongPtr(nint hwnd, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetClassLongPtrW")]
    private static partial nint SetClassLongPtr(nint hwnd, int index, nint value);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, nint lParam);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    /// <summary>
    /// Turns off the drop shadow of this thread's top-level windows whose class name contains
    /// <paramref name="classNameFragment"/>. The shadow is a style of the window class, so this also covers
    /// windows of that class created later.
    /// </summary>
    public static void RemoveDropShadow(string classNameFragment) => EnumThreadWindows(GetCurrentThreadId(), (hwnd, _) =>
    {
        if (GetClassName(hwnd).Contains(classNameFragment, StringComparison.Ordinal))
        {
            var style = GetClassLongPtr(hwnd, GCL_STYLE);
            if ((style & CS_DROPSHADOW) != 0)
                SetClassLongPtr(hwnd, GCL_STYLE, style & ~CS_DROPSHADOW);
        }
        return true;
    }, 0);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryFullProcessImageName(nint process, uint flags, char* exeName, ref uint size);

    /// <summary>The first visible top-level window of <paramref name="processId"/> with the given class.</summary>
    public static nint FindVisibleWindow(int processId, string className)
    {
        nint found = 0;
        EnumWindows((hwnd, _) =>
        {
            GetWindowThreadProcessId(hwnd, out var pid);
            if (pid != processId || !IsWindowVisible(hwnd) || GetClassName(hwnd) != className)
                return true;

            found = hwnd;
            return false;
        }, 0);
        return found;
    }

    /// <summary>
    /// The executable path of a running process. Unlike <c>Process.MainModule</c>, this only needs
    /// limited query access.
    /// </summary>
    public static unsafe string? GetProcessPath(int processId)
    {
        var process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)processId);
        if (process == 0)
            return null;

        try
        {
            var buffer = stackalloc char[1024];
            uint size = 1024;
            return QueryFullProcessImageName(process, 0, buffer, ref size) ? new string(buffer, 0, (int)size) : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private static unsafe string GetClassName(nint hwnd)
    {
        var buffer = stackalloc char[256];
        var length = GetClassName(hwnd, buffer, 256);
        return new string(buffer, 0, length);
    }
}
