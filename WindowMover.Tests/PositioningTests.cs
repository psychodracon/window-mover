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

        WindowChange change = Assert.Single(Plan([MoveRule("Steam", 100, 50, 800, 600)], [window]));

        Assert.Equal(new WindowChange(window, new Rectangle(100, 50, 800, 600), false, null), change);
    }

    [Fact]
    public void Position_only_keeps_the_size_and_size_only_keeps_the_position()
    {
        Rule positionRule = MoveRule("Steam", 100, 50, 0, 0);
        positionRule.Placement.ChangeSize = false;
        Rule sizeRule = MoveRule("Discord", 0, 0, 800, 600);
        sizeRule.Placement.ChangePosition = false;

        IReadOnlyList<WindowChange> changes = Plan([positionRule, sizeRule], [MakeWindow("Steam", 1), MakeWindow("Discord", 2)]);

        Assert.Equal([new Rectangle(100, 50, 300, 200), new Rectangle(10, 20, 800, 600)], changes.Select(change => change.Bounds));
    }

    [Fact]
    public void Window_already_in_place_gets_no_change()
    {
        Assert.Empty(Plan([MoveRule("Steam", 10, 20, 300, 200)], [MakeWindow("Steam")]));
    }

    [Fact]
    public void Unmatched_windows_and_inactive_rules_change_nothing()
    {
        Rule inactive = MoveRule("Steam", 100, 50, 800, 600);
        inactive.Active = false;

        Assert.Empty(Plan([inactive, MoveRule("Discord", 100, 50, 800, 600)], [MakeWindow("Steam")]));
    }

    [Fact]
    public void Later_rule_wins_for_bounds_and_flags_add_up()
    {
        Rule first = MoveRule("Steam", 100, 50, 800, 600);
        first.Placement.Borderless = true;
        Rule second = MoveRule("Steam", 200, 60, 900, 700);

        WindowChange change = Assert.Single(Plan([first, second], [MakeWindow("Steam")]));

        Assert.Equal(new Rectangle(200, 60, 900, 700), change.Bounds);
        Assert.True(change.RemoveBorders);
    }

    [Fact]
    public void Rule_without_move_does_not_stop_later_rules()
    {
        Rule bordersOnly = Rule("Steam");
        bordersOnly.Placement.Borderless = true;

        IReadOnlyList<WindowChange> changes = Plan(
            [bordersOnly, MoveRule("Discord", 100, 50, 800, 600)],
            [MakeWindow("Steam", 1), MakeWindow("Discord", 2)]);

        Assert.Equal(2, changes.Count);
        Assert.Equal(new Rectangle(100, 50, 800, 600), changes[1].Bounds);
    }

    [Fact]
    public void Borders_are_removed_only_from_windows_that_still_have_them()
    {
        Rule rule = Rule("Steam");
        rule.Placement.Borderless = true;

        Assert.True(Assert.Single(Plan([rule], [MakeWindow("Steam")])).RemoveBorders);
        Assert.Empty(Plan([rule], [MakeWindow("Steam", borderless: true)]));
    }

    [Fact]
    public void Always_on_top_is_set_on_any_matched_window_that_is_not_yet_topmost()
    {
        Rule rule = Rule("Steam");
        rule.Placement.AlwaysOnTop = true;

        Assert.True(Assert.Single(Plan([rule], [MakeWindow("Steam")])).Topmost);
        Assert.Empty(Plan([rule], [MakeWindow("Steam", topmost: true)]));
    }

    [Fact]
    public void Always_on_top_is_released_when_no_rule_asks_for_it_any_more()
    {
        Positioning positioning = new Positioning();
        Rule rule = Rule("Steam");
        rule.Placement.AlwaysOnTop = true;
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        rule.Placement.AlwaysOnTop = false;

        WindowChange change = Assert.Single(positioning.Plan([rule], [MakeWindow("Steam", topmost: true)], PassKind.Once));
        Assert.False(change.Topmost);
        Assert.Empty(positioning.Plan([rule], [MakeWindow("Steam", topmost: true)], PassKind.Once));
    }

    [Fact]
    public void Always_on_top_is_released_when_its_rule_is_switched_off_or_deleted()
    {
        Rule rule = Rule("Steam");
        rule.Placement.AlwaysOnTop = true;

        Positioning switchedOff = new Positioning();
        switchedOff.Plan([rule], [MakeWindow("Steam")], PassKind.Once);
        Rule inactive = Helpers.DeepCopy(rule);
        inactive.Active = false;
        Assert.False(Assert.Single(switchedOff.Plan([inactive], [MakeWindow("Steam", topmost: true)], PassKind.Once)).Topmost);

        Positioning deleted = new Positioning();
        deleted.Plan([rule], [MakeWindow("Steam")], PassKind.Once);
        Assert.False(Assert.Single(deleted.Plan([], [MakeWindow("Steam", topmost: true)], PassKind.Once)).Topmost);
    }

    [Fact]
    public void Windows_that_were_topmost_on_their_own_are_never_released()
    {
        Assert.Empty(new Positioning().Plan([Rule("Steam")], [MakeWindow("Steam", topmost: true)], PassKind.Enforce));
    }

    [Fact]
    public void Once_pass_applies_a_rule_only_the_first_time_a_window_matches_it()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);

        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
        // The user moved the window back: it stays where they put it.
        Assert.Empty(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
    }

    [Fact]
    public void Enforce_pass_puts_moved_windows_back()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Enforce));
    }

    [Fact]
    public void Window_that_starts_matching_later_gets_the_rule_then()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);

        Assert.Empty(positioning.Plan([rule], [MakeWindow("Loading...")], PassKind.Once));
        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
    }

    [Fact]
    public void Edited_rule_applies_once_again_but_renaming_it_does_not()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        rule.Name = "Renamed";
        Assert.Empty(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));

        rule.Placement.X = 200;
        Assert.Equal(new Rectangle(200, 50, 800, 600), Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once)).Bounds);
    }

    [Fact]
    public void Rule_switched_off_and_on_again_applies_once_again()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        rule.Active = false;
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);
        rule.Active = true;

        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
    }

    [Fact]
    public void Once_pass_uses_only_the_rules_the_window_has_not_had()
    {
        Positioning positioning = new Positioning();
        Rule moved = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([moved], [MakeWindow("Steam")], PassKind.Once);

        Rule borders = Rule("Steam");
        borders.Placement.Borderless = true;
        WindowChange change = Assert.Single(positioning.Plan([moved, borders], [MakeWindow("Steam")], PassKind.Once));

        Assert.Null(change.Bounds);
        Assert.True(change.RemoveBorders);
    }

    [Fact]
    public void Window_that_closes_and_shows_again_counts_as_new()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        positioning.Plan([rule], [], PassKind.Once);

        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
    }

    [Fact]
    public void Window_that_hides_and_shows_again_between_passes_gets_its_rules_again()
    {
        // Closing an app to the tray hides its window; reopening shows the same window, often where the
        // app last had it. No pass runs while it is hidden, so only the show tells the window apart.
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        positioning.Forget(1);

        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
    }

    [Fact]
    public void Reset_makes_every_rule_apply_once_again()
    {
        Positioning positioning = new Positioning();
        Rule rule = MoveRule("Steam", 100, 50, 800, 600);
        positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once);

        positioning.Reset();

        Assert.Single(positioning.Plan([rule], [MakeWindow("Steam")], PassKind.Once));
    }

    private static IReadOnlyList<WindowChange> Plan(IEnumerable<Rule> rules, IReadOnlyList<Window> snapshot)
    {
        return new Positioning().Plan(rules, snapshot, PassKind.Enforce);
    }
}
