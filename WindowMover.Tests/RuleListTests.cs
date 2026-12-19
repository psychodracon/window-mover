using WindowMover.Classes;
using WindowMover.Classes.Managers;

namespace WindowMover.Tests;

public class RuleListTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "WindowMover.Tests", Guid.NewGuid().ToString());

    private string FilePath => Path.Combine(folder, "data.dat");

    public void Dispose()
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }

    private static Rule MakeRule(string name)
    {
        Rule rule = new Rule { Name = name, Window = { Title = name, TitleMode = WindowCompareTemplate.Match } };
        rule.Placement.ChangePosition = true;
        rule.Placement.X = -1920;
        rule.Placement.Y = 10;
        rule.Hotkeys.Mute.Enabled = true;
        rule.Hotkeys.Mute.Keys = Keys.Control | Keys.M;
        return rule;
    }

    [Fact]
    public void Missing_file_gives_an_empty_list()
    {
        Assert.Empty(new RuleList(FilePath).Rules);
    }

    [Fact]
    public void Saved_rules_load_back_in_order_with_every_field()
    {
        RuleList saved = new RuleList(FilePath);
        saved.Add(MakeRule("Steam"));
        saved.Add(MakeRule("Discord"));
        saved.Rules[1].Active = false;
        Assert.True(saved.Save());

        RuleList loaded = new RuleList(FilePath);

        Assert.Equal(["Steam", "Discord"], loaded.Rules.Select(rule => rule.Name));
        Assert.Equal(System.Text.Json.JsonSerializer.Serialize(saved.Rules), System.Text.Json.JsonSerializer.Serialize(loaded.Rules));
    }

    [Fact]
    public void Adding_a_second_rule_with_the_same_name_throws()
    {
        RuleList rules = new RuleList(FilePath);
        rules.Add(MakeRule("Steam"));

        Assert.Throws<RuleExistsException>(() => rules.Add(MakeRule("Steam")));
    }

    [Fact]
    public void Update_replaces_the_rule_with_the_same_id()
    {
        RuleList rules = new RuleList(FilePath);
        rules.Add(MakeRule("Steam"));
        Rule edited = Helpers.DeepCopy(rules.Rules[0]);
        edited.Name = "Steam client";

        rules.Update(edited);

        Assert.Equal("Steam client", Assert.Single(rules.Rules).Name);
    }

    [Theory]
    [InlineData(0, 2, "B,C,A")]
    [InlineData(2, 0, "C,A,B")]
    [InlineData(1, 1, "A,B,C")]
    [InlineData(0, 3, "A,B,C")]
    public void Move_puts_a_rule_at_the_new_place(int from, int to, string expected)
    {
        RuleList rules = new RuleList(FilePath);
        foreach (string name in new[] { "A", "B", "C" })
            rules.Add(MakeRule(name));

        rules.Move(from, to);

        Assert.Equal(expected, string.Join(",", rules.Rules.Select(rule => rule.Name)));
    }

    [Fact]
    public void Moved_order_is_what_gets_saved()
    {
        RuleList rules = new RuleList(FilePath);
        rules.Add(MakeRule("A"));
        rules.Add(MakeRule("B"));
        rules.Move(1, 0);
        rules.Save();

        Assert.Equal(["B", "A"], new RuleList(FilePath).Rules.Select(rule => rule.Name));
    }
}
