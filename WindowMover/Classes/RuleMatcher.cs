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
    public static IEnumerable<Window> FindMatches(Rule rule, IEnumerable<Window> windows)
    {
        return windows.Where(window => Matches(rule, window));
    }

    public static bool Matches(Rule rule, Window window)
    {
        Criteria own = rule.Window;
        if (IsEmpty(own.Title) && IsEmpty(ClassToCheck(own)) && IsEmpty(ProcessPathToCheck(own)))
            return false;

        if (!MatchesCriteria(window, own))
            return false;

        return !rule.UseParent || window.Parent is not { } parent || MatchesCriteria(parent, rule.Parent);
    }

    private static bool MatchesCriteria(Window window, Criteria criteria)
    {
        return TextMatches(window.Caption, criteria.Title, criteria.TitleMode)
            && TextMatches(window.Class, ClassToCheck(criteria), WindowCompareTemplate.Match)
            && TextMatches(window.ProcessPath, ProcessPathToCheck(criteria), WindowCompareTemplate.Contains);
    }

    private static string? ClassToCheck(Criteria criteria) => criteria.UseClass ? criteria.Class : null;

    private static string? ProcessPathToCheck(Criteria criteria) => criteria.UseProcessPath ? criteria.ProcessPath : null;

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
