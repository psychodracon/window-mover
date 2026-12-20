using System.Runtime.InteropServices;

namespace WindowMover.Classes;

/// <param name="Handle">The window.</param>
/// <param name="Shown">True when it showed, false when its title changed.</param>
public sealed record WindowAppearedEventArgs(nint Handle, bool Shown);

/// <summary>
/// Raises <see cref="WindowAppeared"/> when another app's top-level window shows or changes its title,
/// the moments a window can start matching a rule.
/// </summary>
/// <remarks>
/// Create, use and dispose it on the UI thread: the events arrive through its message loop. Only one
/// can listen at a time.
/// </remarks>
public sealed class WindowEvents : IDisposable
{
    private const uint EVENT_OBJECT_SHOW = 0x8002;
    private const uint EVENT_OBJECT_NAMECHANGE = 0x800C;
    private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
    private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;
    private const int OBJID_WINDOW = 0;
    private const int CHILDID_SELF = 0;
    private const uint GA_ROOT = 2;

    private static WindowEvents? listening;

    private readonly List<nint> hooks = new List<nint>();

    public event EventHandler<WindowAppearedEventArgs>? WindowAppeared;

    public unsafe WindowEvents()
    {
        if (listening != null)
            throw new InvalidOperationException("Another WindowEvents is already listening.");
        listening = this;

        // Two hooks: the event range between them includes location changes, which fire constantly.
        foreach (uint eventId in new[] { EVENT_OBJECT_SHOW, EVENT_OBJECT_NAMECHANGE })
        {
            nint hook = WinApiWrapper.SetWinEventHook(eventId, eventId, nint.Zero, &OnWinEvent, 0, 0,
                WINEVENT_OUTOFCONTEXT | WINEVENT_SKIPOWNPROCESS);
            if (hook != nint.Zero)
                hooks.Add(hook);
        }
    }

    public void Dispose()
    {
        foreach (nint hook in hooks)
            WinApiWrapper.UnhookWinEvent(hook);
        hooks.Clear();

        if (listening == this)
            listening = null;
    }

    [UnmanagedCallersOnly]
    private static void OnWinEvent(nint hook, uint eventId, nint hWnd, int idObject, int idChild, uint threadId, uint time)
    {
        // The same events fire for controls and accessible objects inside windows.
        if (hWnd == nint.Zero || idObject != OBJID_WINDOW || idChild != CHILDID_SELF)
            return;
        if (WinApiWrapper.GetAncestor(hWnd, GA_ROOT) != hWnd)
            return;

        try
        {
            listening?.WindowAppeared?.Invoke(listening, new WindowAppearedEventArgs(hWnd, eventId == EVENT_OBJECT_SHOW));
        }
        catch (Exception exception)
        {
            // An exception must not cross back into native code.
            Console.WriteLine(exception.Message);
        }
    }
}
