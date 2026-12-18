namespace WindowMover.Classes;

/// <summary>
/// Decides which windows a rule applies to. Every comparison ignores case.
/// </summary>
/// <remarks>
/// A rule names up to three criteria for the window itself (title, class, process path) and, when its
/// parent check is on, the same three for the parent. A criterion that is empty, or whose check box is
/// off, is not checked. The title is compared with the rule's compare mode, the class must be equal and
/// the process path must contain the given text. A window without a parent skips the parent criteria.
/// A rule that sets no criterion for the window itself matches nothing, so it can never move every
/// window on screen.
/// </remarks>
public static class RuleMatcher
{
    public static IEnumerable<Window> FindMatches(WindowHandler rule, IEnumerable<Window> windows)
    {
        return windows.Where(window => Matches(rule, window));
    }

    public static bool Matches(WindowHandler rule, Window window)
    {
        string? windowClass = rule.useWindowClass ? rule.windowClass : null;
        string? processPath = rule.useProcessName ? rule.processName : null;

        if (IsEmpty(rule.windowTitle) && IsEmpty(windowClass) && IsEmpty(processPath))
            return false;

        if (!MatchesCriteria(window, rule.windowTitle, rule.windowTitleModifier, windowClass, processPath))
            return false;

        if (!rule.useParent || window.Parent is not { } parent)
            return true;

        return MatchesCriteria(parent,
            rule.parentWindowTitle,
            rule.parentWindowTitleModifier,
            rule.useParentWindowClass ? rule.parentWindowClass : null,
            rule.useParentProcessName ? rule.parentProcessName : null);
    }

    private static bool MatchesCriteria(Window window, string? title, WindowCompareTemplate titleMode, string? windowClass, string? processPath)
    {
        return TextMatches(window.Caption, title, titleMode)
            && TextMatches(window.Class, windowClass, WindowCompareTemplate.Match)
            && TextMatches(window.ProcessPath, processPath, WindowCompareTemplate.Contains);
    }

    private static bool TextMatches(string actual, string? expected, WindowCompareTemplate mode)
    {
        if (IsEmpty(expected))
            return true;

        const StringComparison ignoreCase = StringComparison.OrdinalIgnoreCase;
        return mode switch
        {
            WindowCompareTemplate.Match => actual.Equals(expected, ignoreCase),
            WindowCompareTemplate.BeginsWith => actual.StartsWith(expected, ignoreCase),
            WindowCompareTemplate.EndsWith => actual.EndsWith(expected, ignoreCase),
            WindowCompareTemplate.Contains => actual.Contains(expected, ignoreCase),
            _ => false,
        };
    }

    private static bool IsEmpty([System.Diagnostics.CodeAnalysis.NotNullWhen(false)] string? text)
    {
        return String.IsNullOrEmpty(text);
    }
}
