using WindowMover.Classes;

namespace WindowMover.Tests;

public class PositioningTests
{
    private static readonly Rectangle StartBounds = new Rectangle(10, 20, 300, 200);

    private static Window MakeWindow(string caption, nint handle = 1, bool topmost = false, bool borderless = false)
    {
        return new Window(handle, caption, "AppClass", @"C:\Apps\app.exe", StartBounds, Topmost: topmost, Borderless: borderless);
    }

    private static Rule Rule(string title)
    {
        return new Rule { Window = { Title = title, TitleMode = WindowCompareTemplate.Match } };
    }

    private static Rule MoveRule(string title, int x, int y, int width, int height)
    {
        Rule rule = Rule(title);
        rule.Placement.ChangePosition = true;
        rule.Placement.X = x;
        rule.Placement.Y = y;
        rule.Placement.ChangeSize = true;
        rule.Placement.Width = width;
        rule.Placement.Height = height;
        return rule;
    }

    [Fact]
    public void Matched_window_gets_the_rule_position_and_size()
    {
        Window window = MakeWindow("Steam");

        WindowChange change = Assert.Single(Positioning.Plan([MoveRule("Steam", 100, 50, 800, 600)], [window], 0));

        Assert.Equal(new WindowChange(window, new Rectangle(100, 50, 800, 600), false, false), change);
    }

    [Fact]
    public void Position_only_keeps_the_size_and_size_only_keeps_the_position()
    {
        Rule positionRule = MoveRule("Steam", 100, 50, 0, 0);
        positionRule.Placement.ChangeSize = false;
        Rule sizeRule = MoveRule("Discord", 0, 0, 800, 600);
        sizeRule.Placement.ChangePosition = false;

        IReadOnlyList<WindowChange> changes = Positioning.Plan([positionRule, sizeRule], [MakeWindow("Steam", 1), MakeWindow("Discord", 2)], 0);

        Assert.Equal([new Rectangle(100, 50, 300, 200), new Rectangle(10, 20, 800, 600)], changes.Select(change => change.Bounds));
    }

    [Fact]
    public void Window_already_in_place_gets_no_change()
    {
        Assert.Empty(Positioning.Plan([MoveRule("Steam", 10, 20, 300, 200)], [MakeWindow("Steam")], 0));
    }

    [Fact]
    public void Unmatched_windows_and_inactive_rules_change_nothing()
    {
        Rule inactive = MoveRule("Steam", 100, 50, 800, 600);
        inactive.Active = false;

        Assert.Empty(Positioning.Plan([inactive, MoveRule("Discord", 100, 50, 800, 600)], [MakeWindow("Steam")], 0));
    }

    [Fact]
    public void Later_rule_wins_for_bounds_and_flags_add_up()
    {
        Rule first = MoveRule("Steam", 100, 50, 800, 600);
        first.Placement.Borderless = true;
        Rule second = MoveRule("Steam", 200, 60, 900, 700);

        WindowChange change = Assert.Single(Positioning.Plan([first, second], [MakeWindow("Steam")], 0));

        Assert.Equal(new Rectangle(200, 60, 900, 700), change.Bounds);
        Assert.True(change.RemoveBorders);
    }

    [Fact]
    public void Rule_without_move_does_not_stop_later_rules()
    {
        Rule bordersOnly = Rule("Steam");
        bordersOnly.Placement.Borderless = true;

        IReadOnlyList<WindowChange> changes = Positioning.Plan(
            [bordersOnly, MoveRule("Discord", 100, 50, 800, 600)],
            [MakeWindow("Steam", 1), MakeWindow("Discord", 2)], 0);

        Assert.Equal(2, changes.Count);
        Assert.Equal(new Rectangle(100, 50, 800, 600), changes[1].Bounds);
    }

    [Fact]
    public void Borders_are_removed_only_from_windows_that_still_have_them()
    {
        Rule rule = Rule("Steam");
        rule.Placement.Borderless = true;

        Assert.True(Assert.Single(Positioning.Plan([rule], [MakeWindow("Steam")], 0)).RemoveBorders);
        Assert.Empty(Positioning.Plan([rule], [MakeWindow("Steam", borderless: true)], 0));
    }

    [Fact]
    public void Always_on_top_applies_to_the_foreground_window_that_is_not_yet_topmost()
    {
        Rule rule = Rule("Steam");
        rule.Placement.AlwaysOnTop = true;

        Assert.True(Assert.Single(Positioning.Plan([rule], [MakeWindow("Steam", handle: 7)], 7)).MakeTopmost);
        Assert.Empty(Positioning.Plan([rule], [MakeWindow("Steam", handle: 7)], 8));
        Assert.Empty(Positioning.Plan([rule], [MakeWindow("Steam", handle: 7, topmost: true)], 7));
    }
}
