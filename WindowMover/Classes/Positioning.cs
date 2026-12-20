using System.Text.Json;

namespace WindowMover.Classes;

/// <summary>
/// What one positioning pass changes on one window. Null bounds leave position and size as they are;
/// a null <see cref="Topmost"/> leaves always-on-top as it is, true sets it and false releases it.
/// </summary>
public sealed record WindowChange(Window Window, Rectangle? Bounds, bool RemoveBorders, bool? Topmost);

/// <summary>How a positioning pass treats rules it has already applied to a window.</summary>
public enum PassKind
{
    /// <summary>Applies each rule to a window once: the first time the window matches it.</summary>
    Once,

    /// <summary>Applies every matching rule again, putting back windows that were moved since.</summary>
    Enforce,
}

/// <summary>
/// Positioning passes: apply the active rules to the windows on screen. <see cref="Plan"/> decides
/// what to change from plain data; <see cref="Apply"/> takes a snapshot and carries the plan out.
/// </summary>
/// <remarks>
/// Remembers which rules each window has had and which windows it made always-on-top, so it is not
/// thread-safe: run one pass at a time. A window is forgotten when it leaves the snapshot (closed or
/// hidden) and when <see cref="Forget"/> is called, so it counts as new when it shows again.
/// </remarks>
public sealed class Positioning
{
    // Per window, the fingerprints of the rules applied to it.
    private readonly Dictionary<nint, HashSet<string>> applied = new Dictionary<nint, HashSet<string>>();
    private readonly HashSet<nint> madeTopmost = new HashSet<nint>();

    /// <summary>
    /// The changes the active rules make to a snapshot, at most one per window, leaving out anything
    /// the window already has.
    /// </summary>
    /// <remarks>
    /// <para>
    /// When several rules match a window, later rules win for position and size, and borders are
    /// removed if any of them asks. A <see cref="PassKind.Once"/> pass uses only the rules the window
    /// has not had yet; a rule that was edited, or switched off and on again, counts as not had.
    /// </para>
    /// <para>
    /// Always-on-top holds in every pass while an active rule that asks for it matches the window. When
    /// none does any more, it is released, but only on windows this instance made always-on-top.
    /// </para>
    /// </remarks>
    public IReadOnlyList<WindowChange> Plan(IEnumerable<Rule> rules, IReadOnlyList<Window> snapshot, PassKind kind)
    {
        List<(Rule Rule, string Fingerprint)> activeRules = rules
            .Where(rule => rule.Active)
            .Select(rule => (rule, Fingerprint(rule)))
            .ToList();
        Prune(snapshot, activeRules.Select(entry => entry.Fingerprint).ToHashSet());

        List<WindowChange> changes = new List<WindowChange>();
        foreach (Window window in snapshot)
        {
            if (!applied.TryGetValue(window.Handle, out HashSet<string>? had))
                applied[window.Handle] = had = new HashSet<string>();

            Point location = window.Bounds.Location;
            Size size = window.Bounds.Size;
            bool borderless = false;
            bool alwaysOnTop = false;

            foreach ((Rule rule, string fingerprint) in activeRules.Where(entry => RuleMatcher.Matches(entry.Rule, window)))
            {
                alwaysOnTop |= rule.Placement.AlwaysOnTop;

                bool isNew = had.Add(fingerprint);
                if (kind == PassKind.Once && !isNew)
                    continue;

                if (rule.Placement.ChangePosition)
                    location = new Point(rule.Placement.X, rule.Placement.Y);
                if (rule.Placement.ChangeSize)
                    size = new Size(rule.Placement.Width, rule.Placement.Height);
                borderless |= rule.Placement.Borderless;
            }

            Rectangle bounds = new Rectangle(location, size);
            Rectangle? newBounds = bounds == window.Bounds ? null : bounds;
            bool removeBorders = borderless && !window.Borderless;
            bool? topmost = PlanTopmost(window, alwaysOnTop);

            if (newBounds != null || removeBorders || topmost != null)
                changes.Add(new WindowChange(window, newBounds, removeBorders, topmost));
        }

        return changes;
    }

    /// <summary>Forgets which rules each window has had, so the next pass of either kind applies them all.</summary>
    public void Reset()
    {
        applied.Clear();
    }

    /// <summary>
    /// Forgets which rules a window has had, so the next pass applies them all again. Call it when the
    /// window shows: an app reopened from the tray shows the same window, often where it last had it.
    /// </summary>
    public void Forget(nint handle)
    {
        applied.Remove(handle);
    }

    /// <summary>Runs one positioning pass on the windows on screen.</summary>
    public void Apply(Desktop desktop, IEnumerable<Rule> rules, PassKind kind)
    {
        foreach (WindowChange change in Plan(rules, desktop.Snapshot(), kind))
        {
            if (change.Topmost is { } topmost)
                desktop.SetTopmost(change.Window, topmost);
            if (change.RemoveBorders)
                desktop.SetBorderless(change.Window);
            if (change.Bounds is { } bounds)
                desktop.Move(change.Window, bounds);
        }
    }

    private bool? PlanTopmost(Window window, bool alwaysOnTop)
    {
        if (alwaysOnTop)
        {
            if (window.Topmost)
                return null;
            madeTopmost.Add(window.Handle);
            return true;
        }

        if (!madeTopmost.Remove(window.Handle))
            return null;
        // Already released by someone else: nothing left to undo.
        return window.Topmost ? false : null;
    }

    private void Prune(IReadOnlyList<Window> snapshot, HashSet<string> activeFingerprints)
    {
        HashSet<nint> onScreen = snapshot.Select(window => window.Handle).ToHashSet();

        foreach (nint handle in applied.Keys.Where(handle => !onScreen.Contains(handle)).ToList())
            applied.Remove(handle);
        madeTopmost.IntersectWith(onScreen);

        foreach (HashSet<string> had in applied.Values)
            had.IntersectWith(activeFingerprints);
    }

    /// <summary>Everything about a rule that decides which windows it matches and what it does to them.</summary>
    private static string Fingerprint(Rule rule)
    {
        return JsonSerializer.Serialize(new { rule.Id, rule.Window, rule.UseParent, rule.Parent, rule.Placement });
    }
}
