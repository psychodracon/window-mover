namespace WindowMover.Classes;

/// <summary>What one positioning pass changes on one window. Null bounds leave position and size as they are.</summary>
public sealed record WindowChange(Window Window, Rectangle? Bounds, bool RemoveBorders, bool MakeTopmost);

/// <summary>
/// A positioning pass: applies the active rules to the windows on screen. <see cref="Plan"/> decides
/// what to change from plain data; <see cref="Apply"/> takes a snapshot and carries the plan out.
/// </summary>
public static class Positioning
{
    /// <summary>
    /// The changes the active rules make to a snapshot, at most one per window, leaving out anything
    /// the window already has.
    /// </summary>
    /// <remarks>
    /// When several rules match a window, later rules win for position and size, and borders are
    /// removed or always-on-top set if any of them asks. Always-on-top takes effect only while the
    /// window is the foreground window.
    /// </remarks>
    public static IReadOnlyList<WindowChange> Plan(IEnumerable<Rule> rules, IReadOnlyList<Window> snapshot, nint foregroundWindow)
    {
        List<Rule> activeRules = rules.Where(rule => rule.Active).ToList();
        List<WindowChange> changes = new List<WindowChange>();

        foreach (Window window in snapshot)
        {
            Point location = window.Bounds.Location;
            Size size = window.Bounds.Size;
            bool borderless = false;
            bool alwaysOnTop = false;

            foreach (Rule rule in activeRules.Where(rule => RuleMatcher.Matches(rule, window)))
            {
                if (rule.Placement.ChangePosition)
                    location = new Point(rule.Placement.X, rule.Placement.Y);
                if (rule.Placement.ChangeSize)
                    size = new Size(rule.Placement.Width, rule.Placement.Height);
                borderless |= rule.Placement.Borderless;
                alwaysOnTop |= rule.Placement.AlwaysOnTop;
            }

            Rectangle bounds = new Rectangle(location, size);
            Rectangle? newBounds = bounds == window.Bounds ? null : bounds;
            bool removeBorders = borderless && !window.Borderless;
            bool makeTopmost = alwaysOnTop && window.Handle == foregroundWindow && !window.Topmost;

            if (newBounds != null || removeBorders || makeTopmost)
                changes.Add(new WindowChange(window, newBounds, removeBorders, makeTopmost));
        }

        return changes;
    }

    /// <summary>Runs one positioning pass on the windows on screen.</summary>
    public static void Apply(Desktop desktop, IEnumerable<Rule> rules)
    {
        IReadOnlyList<Window> snapshot = desktop.Snapshot();

        foreach (WindowChange change in Plan(rules, snapshot, desktop.GetForegroundWindow()))
        {
            if (change.MakeTopmost)
                desktop.SetTopmost(change.Window, true);
            if (change.RemoveBorders)
                desktop.SetBorderless(change.Window);
            if (change.Bounds is { } bounds)
                desktop.Move(change.Window, bounds);
        }
    }
}
