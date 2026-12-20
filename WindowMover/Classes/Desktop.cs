using System.Runtime.InteropServices;
using WindowMover.Classes.Wrappers.Enums;
using Index = WindowMover.Classes.Wrappers.Enums.Index;

namespace WindowMover.Classes;

/// <summary>
/// The windows on screen: reads them as <see cref="Window"/> snapshots and moves or restyles them.
/// </summary>
/// <remarks>
/// Holds no state, so the positioning timer and the hotkey handler can use it at the same time. Every
/// snapshot reads process paths fresh. A window closed in the meantime is left out of a snapshot, and
/// changing it later does nothing.
/// </remarks>
public sealed class Desktop
{
    private const uint GA_ROOT = 2;
    private const int SM_CXFULLSCREEN = 16;
    private const int SM_CYFULLSCREEN = 17;

    // The frame styles SetBorderless removes; a window with none of them counts as borderless.
    private const long BorderStyles = (long)(WindowStyle.WS_CAPTION | WindowStyle.WS_THICKFRAME | WindowStyle.WS_MINIMIZE | WindowStyle.WS_MAXIMIZE | WindowStyle.WS_SYSMENU);
    private const long BorderExtendedStyles = (long)(WindowExtStyle.WS_EX_DLGMODALFRAME | WindowExtStyle.WS_EX_CLIENTEDGE | WindowExtStyle.WS_EX_STATICEDGE);

    /// <summary>Every visible top-level window, except the desktop itself.</summary>
    public IReadOnlyList<Window> Snapshot()
    {
        nint shellWindow = WinApiWrapper.GetShellWindow();
        Dictionary<uint, string> processPaths = new Dictionary<uint, string>();
        List<Window> windows = new List<Window>();

        foreach (nint hWnd in EnumerateTopLevelWindows())
        {
            if (hWnd == shellWindow || !WinApiWrapper.IsWindowVisible(hWnd))
                continue;

            if (Describe(hWnd, processPaths) is { } window)
                windows.Add(window);
        }

        return windows;
    }

    /// <summary>One window and its parent, or null if it no longer exists.</summary>
    public Window? Describe(nint hWnd)
    {
        return Describe(hWnd, new Dictionary<uint, string>());
    }

    /// <summary>
    /// The window under a screen point: the top-level window, or with <paramref name="deepest"/> the
    /// smallest child window. Returns zero if there is none.
    /// </summary>
    public nint WindowAt(Point screenPoint, bool deepest)
    {
        // WindowFromPoint returns the deepest child under the cursor, such as the render surface of a
        // WebView2, Electron or CEF app. Rules are matched against top-level windows only.
        nint hWnd = WinApiWrapper.WindowFromPoint(screenPoint);
        if (hWnd == nint.Zero)
            return nint.Zero;

        if (deepest)
            return SmallestChildAt(hWnd, screenPoint);

        nint root = WinApiWrapper.GetAncestor(hWnd, GA_ROOT);
        return root == nint.Zero ? hWnd : root;
    }

    public nint GetForegroundWindow()
    {
        return WinApiWrapper.GetForegroundWindow();
    }

    public void Activate(nint hWnd)
    {
        WinApiWrapper.SetForegroundWindow(hWnd);
    }

    public void Move(Window window, Rectangle bounds)
    {
        WinApiWrapper.MoveWindow(window.Handle, bounds.X, bounds.Y, bounds.Width, bounds.Height, true);
    }

    public void SetTopmost(Window window, bool topmost)
    {
        InsertAfter insertAfter = topmost ? InsertAfter.nint_TOPMOST : InsertAfter.nint_NOTOPMOST;
        WinApiWrapper.SetWindowPos(window.Handle, (nint)insertAfter, 0, 0, 0, 0,
            (uint)(WindowSPFlags.SWP_FRAMECHANGED | WindowSPFlags.SWP_NOMOVE | WindowSPFlags.SWP_NOSIZE | WindowSPFlags.SWP_NOACTIVATE));
    }

    /// <summary>Removes the title bar, sizing border and edges.</summary>
    public void SetBorderless(Window window)
    {
        long style = WinApiWrapper.GetWindowLongPtr(window.Handle, (int)Index.GWL_STYLE);
        WinApiWrapper.SetWindowLongPtr(window.Handle, (int)Index.GWL_STYLE, (nint)(style & ~BorderStyles));

        long extendedStyle = WinApiWrapper.GetWindowLongPtr(window.Handle, (int)Index.GWL_EXSTYLE);
        WinApiWrapper.SetWindowLongPtr(window.Handle, (int)Index.GWL_EXSTYLE, (nint)(extendedStyle & ~BorderExtendedStyles));

        WinApiWrapper.SetWindowPos(window.Handle, 0, 0, 0, 0, 0,
            (uint)(WindowSPFlags.SWP_FRAMECHANGED | WindowSPFlags.SWP_NOMOVE | WindowSPFlags.SWP_NOSIZE |
                   WindowSPFlags.SWP_NOZORDER | WindowSPFlags.SWP_NOOWNERZORDER | WindowSPFlags.SWP_NOACTIVATE));
    }

    private static Window? Describe(nint hWnd, Dictionary<uint, string> processPaths)
    {
        if (DescribeOne(hWnd, processPaths) is not { } window)
            return null;

        nint hWndParent = WinApiWrapper.GetParent(hWnd);
        if (hWndParent == nint.Zero)
            return window;

        return window with { Parent = DescribeOne(hWndParent, processPaths) };
    }

    private static Window? DescribeOne(nint hWnd, Dictionary<uint, string> processPaths)
    {
        if (!WinApiWrapper.GetWindowRect(hWnd, out WinApiWrapper.RECT rect))
            return null;

        long style = WinApiWrapper.GetWindowLongPtr(hWnd, (int)Index.GWL_STYLE);
        long extendedStyle = WinApiWrapper.GetWindowLongPtr(hWnd, (int)Index.GWL_EXSTYLE);

        return new Window(hWnd, GetCaption(hWnd), GetClassName(hWnd), GetProcessPath(hWnd, processPaths), rect.ToRectangle(),
            Topmost: (extendedStyle & (long)WindowExtStyle.WS_EX_TOPMOST) != 0,
            Borderless: (style & BorderStyles) == 0 && (extendedStyle & BorderExtendedStyles) == 0);
    }

    private static unsafe List<nint> EnumerateTopLevelWindows()
    {
        List<nint> handles = new List<nint>();
        GCHandle<List<nint>> handlesHandle = new GCHandle<List<nint>>(handles);
        try
        {
            WinApiWrapper.EnumWindows(&CollectWindowHandle, GCHandle<List<nint>>.ToIntPtr(handlesHandle));
        }
        finally
        {
            handlesHandle.Dispose();
        }
        return handles;
    }

    [UnmanagedCallersOnly]
    private static int CollectWindowHandle(nint hWnd, nint lParam)
    {
        GCHandle<List<nint>>.FromIntPtr(lParam).Target.Add(hWnd);
        return 1;
    }

    private static string GetCaption(nint hWnd)
    {
        int length = WinApiWrapper.GetWindowTextLength(hWnd);
        char[] buffer = new char[length + 1];
        int copied = WinApiWrapper.GetWindowText(hWnd, buffer, buffer.Length);
        return new string(buffer, 0, copied);
    }

    private static string GetClassName(nint hWnd)
    {
        // Window class names are limited to 256 characters.
        char[] buffer = new char[257];
        int copied = WinApiWrapper.GetClassName(hWnd, buffer, buffer.Length);
        return new string(buffer, 0, copied);
    }

    private static string GetProcessPath(nint hWnd, Dictionary<uint, string> processPaths)
    {
        WinApiWrapper.GetWindowThreadProcessId(hWnd, out uint processId);
        if (processId == 0)
            return "";

        if (!processPaths.TryGetValue(processId, out string? path))
        {
            path = QueryProcessPath(processId);
            processPaths[processId] = path;
        }
        return path;
    }

    private static string QueryProcessPath(uint processId)
    {
        // Limited information access also works for elevated processes, unlike Process.MainModule.
        const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        nint process = WinApiWrapper.OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process == nint.Zero)
            return "";

        try
        {
            char[] buffer = new char[32768];
            int length = buffer.Length;
            return WinApiWrapper.QueryFullProcessImageName(process, 0, buffer, ref length)
                ? new string(buffer, 0, length)
                : "";
        }
        finally
        {
            WinApiWrapper.CloseHandle(process);
        }
    }

    private static nint SmallestChildAt(nint hWndParent, WinApiWrapper.POINT point)
    {
        WinApiWrapper.POINT clientPoint = point;
        if (!WinApiWrapper.ScreenToClient(hWndParent, ref clientPoint))
            return hWndParent;

        nint hWndChild = WinApiWrapper.ChildWindowFromPointEx(hWndParent, clientPoint, 0);
        if (hWndChild == nint.Zero)
            return hWndParent;

        if (!WinApiWrapper.IsChild(WinApiWrapper.GetParent(hWndChild), hWndChild))
            return hWndChild;

        // Siblings can overlap: take the smallest one that contains the point.
        nint smallest = hWndChild;
        long smallestArea = (long)WinApiWrapper.GetSystemMetrics(SM_CXFULLSCREEN) * WinApiWrapper.GetSystemMetrics(SM_CYFULLSCREEN);
        for (nint sibling = hWndChild; sibling != nint.Zero; sibling = WinApiWrapper.GetWindow(sibling, (uint)Cmd.GW_nintNEXT))
        {
            if (!WinApiWrapper.GetWindowRect(sibling, out WinApiWrapper.RECT rect))
                continue;

            Rectangle bounds = rect.ToRectangle();
            long area = (long)bounds.Width * bounds.Height;
            if (bounds.Contains(point) && area < smallestArea)
            {
                smallestArea = area;
                smallest = sibling;
            }
        }
        return smallest;
    }
}
