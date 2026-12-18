namespace WindowMover.Classes;

/// <summary>
/// One window as it was when a <see cref="Desktop"/> snapshot was taken. Plain data: reading it calls
/// no Win32 API, so rule matching can be tested on hand-built windows.
/// </summary>
/// <param name="Handle">The window handle; it may be closed by the time it is used.</param>
/// <param name="Caption">The window title, or empty.</param>
/// <param name="Class">The window class name.</param>
/// <param name="ProcessPath">Full path of the owning process's executable, or empty if it can't be read.</param>
/// <param name="Bounds">Position and size in screen coordinates.</param>
/// <param name="Parent">The parent or owner window, without its own parent; null for a window that has none.</param>
/// <param name="Topmost">Whether the window stays above all non-topmost windows.</param>
/// <param name="Borderless">Whether the window has none of the frame styles <see cref="Desktop.SetBorderless"/> removes.</param>
public sealed record Window(nint Handle, string Caption, string Class, string ProcessPath, Rectangle Bounds, Window? Parent = null, bool Topmost = false, bool Borderless = false);
