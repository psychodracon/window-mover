using WindowMover.Classes;

namespace WindowMover.Tests;

public class RuleMatcherTests
{
    private static Window MakeWindow(string caption, string windowClass = "AppClass", string processPath = @"C:\Apps\app.exe", Window? parent = null)
    {
        return new Window(1, caption, windowClass, processPath, new Rectangle(0, 0, 100, 100), parent);
    }

    private static Rule TitleRule(string title, WindowCompareTemplate mode = WindowCompareTemplate.Contains)
    {
        return new Rule { Window = { Title = title, TitleMode = mode } };
    }

    [Theory]
    [InlineData(WindowCompareTemplate.Match, "Epic Games Launcher", true)]
    [InlineData(WindowCompareTemplate.Match, "Epic Games", false)]
    [InlineData(WindowCompareTemplate.BeginsWith, "Epic", true)]
    [InlineData(WindowCompareTemplate.BeginsWith, "Launcher", false)]
    [InlineData(WindowCompareTemplate.EndsWith, "Launcher", true)]
    [InlineData(WindowCompareTemplate.EndsWith, "Epic", false)]
    [InlineData(WindowCompareTemplate.Contains, "Games", true)]
    [InlineData(WindowCompareTemplate.Contains, "Steam", false)]
    public void Title_is_compared_with_the_rule_compare_mode(WindowCompareTemplate mode, string title, bool expected)
    {
        Assert.Equal(expected, RuleMatcher.Matches(TitleRule(title, mode), MakeWindow("Epic Games Launcher")));
    }

    [Fact]
    public void Comparisons_ignore_case()
    {
        Rule rule = TitleRule("EPIC games", WindowCompareTemplate.BeginsWith);
        rule.Window.UseClass = true;
        rule.Window.Class = "appclass";
        rule.Window.UseProcessPath = true;
        rule.Window.ProcessPath = "APP.EXE";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Epic Games Launcher")));
    }

    [Fact]
    public void Class_must_be_equal_when_checked()
    {
        Rule rule = TitleRule("Steam");
        rule.Window.UseClass = true;
        rule.Window.Class = "SDL_app";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Steam", "SDL_app")));
        Assert.False(RuleMatcher.Matches(rule, MakeWindow("Steam", "SDL_app_2")));
    }

    [Fact]
    public void Class_is_ignored_when_not_checked()
    {
        Rule rule = TitleRule("Steam");
        rule.Window.Class = "SDL_app";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Steam", "Other")));
    }

    [Fact]
    public void Process_path_must_contain_the_text_when_checked()
    {
        Rule rule = TitleRule("Discord");
        rule.Window.UseProcessPath = true;
        rule.Window.ProcessPath = "discord.exe";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Discord", processPath: @"C:\Users\me\Discord\discord.exe")));
        Assert.False(RuleMatcher.Matches(rule, MakeWindow("Discord", processPath: @"C:\Browser\chrome.exe")));
    }

    [Fact]
    public void Checked_but_empty_criteria_are_not_checked()
    {
        Rule rule = TitleRule("Steam");
        rule.Window.UseClass = true;
        rule.Window.Class = "";
        rule.Window.UseProcessPath = true;
        rule.Window.ProcessPath = "";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Steam")));
    }

    [Fact]
    public void Rule_without_title_matches_by_class()
    {
        Rule rule = new Rule { Window = { UseClass = true, Class = "Chrome_WidgetWin_1" } };

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Anything", "Chrome_WidgetWin_1")));
        Assert.False(RuleMatcher.Matches(rule, MakeWindow("Anything", "Other")));
    }

    [Fact]
    public void Rule_without_any_criterion_matches_nothing()
    {
        Rule rule = new Rule { Window = { UseClass = true, UseProcessPath = true } };

        Assert.False(RuleMatcher.Matches(rule, MakeWindow("")));
        Assert.False(RuleMatcher.Matches(rule, MakeWindow("Steam")));
    }

    [Theory]
    [InlineData(WindowCompareTemplate.Match, "Epic Games Launcher", true)]
    [InlineData(WindowCompareTemplate.BeginsWith, "Epic", true)]
    [InlineData(WindowCompareTemplate.EndsWith, "Launcher", true)]
    [InlineData(WindowCompareTemplate.EndsWith, "Legacy Window", false)]
    [InlineData(WindowCompareTemplate.Contains, "Games", true)]
    [InlineData(WindowCompareTemplate.Contains, "Steam", false)]
    public void Parent_title_is_compared_with_the_parent_compare_mode(WindowCompareTemplate mode, string parentTitle, bool expected)
    {
        Rule rule = TitleRule("Chrome Legacy Window");
        rule.UseParent = true;
        rule.Parent.Title = parentTitle;
        rule.Parent.TitleMode = mode;

        Window window = MakeWindow("Chrome Legacy Window", parent: MakeWindow("Epic Games Launcher"));

        Assert.Equal(expected, RuleMatcher.Matches(rule, window));
    }

    [Fact]
    public void Parent_class_and_process_are_checked_when_ticked()
    {
        Rule rule = TitleRule("Popup");
        rule.UseParent = true;
        rule.Parent.Title = "Main";
        rule.Parent.UseClass = true;
        rule.Parent.Class = "MainClass";
        rule.Parent.UseProcessPath = true;
        rule.Parent.ProcessPath = "main.exe";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Popup", parent: MakeWindow("Main", "MainClass", @"C:\main.exe"))));
        Assert.False(RuleMatcher.Matches(rule, MakeWindow("Popup", parent: MakeWindow("Main", "Other", @"C:\main.exe"))));
        Assert.False(RuleMatcher.Matches(rule, MakeWindow("Popup", parent: MakeWindow("Main", "MainClass", @"C:\other.exe"))));
    }

    [Fact]
    public void Parent_criteria_are_skipped_for_a_window_without_parent()
    {
        Rule rule = TitleRule("Epic Games Launcher");
        rule.UseParent = true;
        rule.Parent.Title = "Something else";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Epic Games Launcher")));
    }

    [Fact]
    public void Parent_criteria_apply_to_each_window_regardless_of_order()
    {
        Rule rule = TitleRule("Chat");
        rule.UseParent = true;
        rule.Parent.Title = "Teams";

        Window withoutParent = MakeWindow("Chat");
        Window wrongParent = MakeWindow("Chat", parent: MakeWindow("Slack"));
        Window rightParent = MakeWindow("Chat", parent: MakeWindow("Teams"));

        Assert.Equal([withoutParent, rightParent], RuleMatcher.FindMatches(rule, [withoutParent, wrongParent, rightParent]));
    }

    [Fact]
    public void Parent_criteria_are_ignored_when_parent_check_is_off()
    {
        Rule rule = TitleRule("Chat");
        rule.Parent.Title = "Teams";

        Assert.True(RuleMatcher.Matches(rule, MakeWindow("Chat", parent: MakeWindow("Slack"))));
    }
}
