using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace PetitFpsUnlocker.Interop;

internal static partial class NativeMethods
{
    // Windows. The enumerators take a managed callback, which only DllImport can marshal.
    private delegate bool EnumWindowsProc(nint hwnd, nint lParam);

    [LibraryImport("user32.dll")]
    private static partial uint GetWindowThreadProcessId(nint hwnd, out uint processId);

    [LibraryImport("user32.dll")]
    private static partial nint GetForegroundWindow();

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool IsWindowVisible(nint hwnd);

    [LibraryImport("user32.dll", EntryPoint = "GetClassNameW", StringMarshalling = StringMarshalling.Utf16)]
    private static unsafe partial int GetClassName(nint hwnd, char* className, int maxCount);

    [LibraryImport("user32.dll")]
    public static partial nint WindowFromDC(nint hdc);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, nint lParam);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumThreadWindows(uint threadId, EnumWindowsProc callback, nint lParam);

    // Window class styles
    private const int GCL_STYLE = -26;
    private const nint CS_DROPSHADOW = 0x20000;

    [LibraryImport("user32.dll", EntryPoint = "GetClassLongPtrW")]
    private static partial nint GetClassLongPtr(nint hwnd, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetClassLongPtrW")]
    private static partial nint SetClassLongPtr(nint hwnd, int index, nint value);

    // Layered windows, which show an image with see-through pixels in place of what they paint
    private const int GWL_EXSTYLE = -20;
    private const nint WS_EX_LAYERED = 0x80000;
    private const uint ULW_ALPHA = 2;

    [StructLayout(LayoutKind.Sequential)]
    private struct BlendFunction(byte alpha)
    {
        private readonly byte _op = 0; // AC_SRC_OVER
        private readonly byte _flags = 0;
        private readonly byte _alpha = alpha;
        private readonly byte _format = 1; // AC_SRC_ALPHA
    }

    // A SIZE or POINT.
    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Pair(int X, int Y);

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial nint GetWindowLongPtr(nint hwnd, int index);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial nint SetWindowLongPtr(nint hwnd, int index, nint value);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UpdateLayeredWindow(nint hwnd, nint screenDc, nint position, in Pair size, nint sourceDc,
        in Pair sourcePosition, int key, in BlendFunction blend, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UpdateLayeredWindow(nint hwnd, nint screenDc, nint position, nint size, nint sourceDc,
        nint sourcePosition, int key, in BlendFunction blend, uint flags);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetLayeredWindowAttributes(nint hwnd, out int key, out byte alpha, out uint flags);

    [LibraryImport("gdi32.dll")]
    private static partial nint CreateCompatibleDC(nint dc);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteDC(nint dc);

    [LibraryImport("gdi32.dll")]
    private static partial nint SelectObject(nint dc, nint gdiObject);

    [LibraryImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeleteObject(nint gdiObject);

    /// <summary>
    /// Shows <paramref name="image"/>, with its see-through pixels, as <paramref name="hwnd"/>'s whole content, faded to
    /// <paramref name="opacity"/>. From then on the window shows nothing it paints.
    /// </summary>
    public static void ShowLayered(nint hwnd, Bitmap image, byte opacity)
    {
        // A window faded by a single opacity, as tooltips are, takes an image only once made layered afresh.
        var style = GetWindowLongPtr(hwnd, GWL_EXSTYLE);
        var faded = GetLayeredWindowAttributes(hwnd, out _, out _, out _);
        if (faded)
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, style & ~WS_EX_LAYERED);
        if (faded || (style & WS_EX_LAYERED) == 0)
            SetWindowLongPtr(hwnd, GWL_EXSTYLE, style | WS_EX_LAYERED);

        var bitmap = image.GetHbitmap(Color.FromArgb(0));
        var dc = CreateCompatibleDC(0);
        var old = SelectObject(dc, bitmap);
        UpdateLayeredWindow(hwnd, 0, 0, new Pair(image.Width, image.Height), dc, new Pair(0, 0), 0, new BlendFunction(opacity), ULW_ALPHA);
        SelectObject(dc, old);
        DeleteDC(dc);
        DeleteObject(bitmap);
    }

    /// <summary>Fades a window <see cref="ShowLayered"/> has shown, keeping its image.</summary>
    public static void FadeLayered(nint hwnd, byte opacity) =>
        UpdateLayeredWindow(hwnd, 0, 0, 0, 0, 0, 0, new BlendFunction(opacity), ULW_ALPHA);

    // Processes and threads
    private const uint PROCESS_VM_OPERATION = 0x0008;
    private const uint PROCESS_VM_READ = 0x0010;
    private const uint PROCESS_VM_WRITE = 0x0020;
    private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;

    [LibraryImport("kernel32.dll", SetLastError = true)]
    private static partial nint OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inheritHandle, uint processId);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool ReadProcessMemory(SafeProcessHandle process, nint address, Span<byte> buffer, nuint size, out nuint read);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    public static partial bool WriteProcessMemory(SafeProcessHandle process, nint address, in int value, nuint size, out nuint written);

    /// <summary>Opens a process to read and write its memory. The handle is invalid on failure.</summary>
    public static SafeProcessHandle OpenProcessMemory(int processId) =>
        new(OpenProcess(PROCESS_VM_OPERATION | PROCESS_VM_READ | PROCESS_VM_WRITE, false, (uint)processId), ownsHandle: true);

    [LibraryImport("kernel32.dll", EntryPoint = "QueryFullProcessImageNameW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static unsafe partial bool QueryFullProcessImageName(nint process, uint flags, char* exeName, ref uint size);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();

    // Fonts

    /// <summary>Makes a font in memory available to GDI, for this process only.</summary>
    [LibraryImport("gdi32.dll")]
    public static partial nint AddFontMemResourceEx(nint font, uint size, nint reserved, out uint fontCount);

    // Desktop Window Manager
    public const uint DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    public const uint DWMWA_BORDER_COLOR = 34;
    public const uint DWMWA_CAPTION_COLOR = 35;
    public const uint DWMWA_TEXT_COLOR = 36;
    public const int DWMWCP_ROUND = 2;

    /// <summary>Sets a 32-bit window attribute. Windows 10 lacks the ones above and fails harmlessly.</summary>
    [LibraryImport("dwmapi.dll")]
    public static partial int DwmSetWindowAttribute(nint hwnd, uint attribute, in int value, uint size);

    // System settings
    private const uint SPI_GETCLIENTAREAANIMATION = 0x1042;

    [LibraryImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SystemParametersInfo(uint action, uint param, [MarshalAs(UnmanagedType.Bool)] out bool value, uint winIni);

    /// <summary>Whether Windows' "Animation effects" setting is on.</summary>
    public static bool AnimationsEnabled => !SystemParametersInfo(SPI_GETCLIENTAREAANIMATION, 0, out var enabled, 0) || enabled;

    /// <summary>Waits for the desktop's next frame to be composed. Returns an HRESULT, negative if it couldn't wait.</summary>
    [LibraryImport("dwmapi.dll")]
    public static partial int DwmFlush();

    /// <summary>Whether the active window belongs to the process.</summary>
    public static bool IsInForeground(int processId)
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
        return pid == processId;
    }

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
    /// Removes the drop shadow from this thread's windows whose class name contains <paramref name="classNameFragment"/>.
    /// The shadow is a class style, so later windows of the class lose it too.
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

    /// <summary>Unlike <c>Process.MainModule</c>, this only needs limited query access.</summary>
    public static unsafe string? GetProcessPath(int processId)
    {
        var process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, (uint)processId);
        if (process == 0)
            return null;

        try
        {
            const int capacity = 1024;
            var buffer = stackalloc char[capacity];
            var size = (uint)capacity;
            return QueryFullProcessImageName(process, 0, buffer, ref size) ? new string(buffer, 0, (int)size) : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private static unsafe string GetClassName(nint hwnd)
    {
        // Window class names are at most 256 characters.
        const int capacity = 256;
        var buffer = stackalloc char[capacity];
        var length = GetClassName(hwnd, buffer, capacity);
        return new string(buffer, 0, length);
    }
}
