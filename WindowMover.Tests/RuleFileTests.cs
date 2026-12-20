using System.Text;
using WindowMover.Classes;
using WindowMover.Classes.Migrations;

namespace WindowMover.Tests;

public class RuleFileTests : IDisposable
{
    // A data.dat as WindowMover 1.0.2 saved it: a JSON array of flat WindowHandler objects, enums as
    // numbers, including fields it never used.
    private const string V1File = """
        [
          {
            "handlerName": "Epic Games",
            "handlerActive": true,
            "windowTitle": "Epic Games Launcher",
            "windowTitleModifier": 3,
            "windowClass": "Chrome_WidgetWin_1",
            "useWindowClass": true,
            "windowText": null,
            "windowHiddenText": null,
            "processName": "EpicGamesLauncher.exe",
            "useProcessName": true,
            "useParent": true,
            "parentWindowTitle": "Parent",
            "parentWindowTitleModifier": 2,
            "parentWindowClass": "ParentClass",
            "useParentWindowClass": true,
            "parentProcessName": "parent.exe",
            "useParentProcessName": true,
            "changePosition": true,
            "positionX": 756,
            "positionY": 357,
            "changeSize": true,
            "sizeX": 1264,
            "sizeY": 711,
            "alwaysOnTop": true,
            "borderless": true,
            "lastHandle": 0,
            "toggleMute": true,
            "toggleSound": false,
            "toggleCamera": true,
            "toggleMuteIsGlobal": true,
            "toggleSoundIsGlobal": false,
            "toggleCameraIsGlobal": false,
            "toggleMuteHotkey": 131149,
            "toggleSoundHotkey": 0,
            "toggleCameraHotkey": 196694,
            "guid": "0b8f6a52-6f0e-4a3c-9a54-2b8d0c0d8f11"
          },
          {
            "handlerName": "Discord",
            "handlerActive": false,
            "windowTitle": null,
            "windowTitleModifier": 0,
            "windowClass": null,
            "useWindowClass": false,
            "processName": null,
            "useProcessName": false,
            "guid": "00000000-0000-0000-0000-000000000000"
          }
        ]
        """;

    private readonly string directory = Path.Combine(Path.GetTempPath(), "WindowMover.Tests", Guid.NewGuid().ToString());

    public RuleFileTests()
    {
        Directory.CreateDirectory(directory);
    }

    public void Dispose()
    {
        Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public void V1_rule_keeps_every_field()
    {
        Rule rule = RuleFileV1.Migrate(Encoding.UTF8.GetBytes(V1File))[0];

        Assert.Equal(Guid.Parse("0b8f6a52-6f0e-4a3c-9a54-2b8d0c0d8f11"), rule.Id);
        Assert.Equal("Epic Games", rule.Name);
        Assert.True(rule.Active);

        Assert.Equal("Epic Games Launcher", rule.Window.Title);
        Assert.Equal(WindowCompareTemplate.Contains, rule.Window.TitleMode);
        Assert.Equal("Chrome_WidgetWin_1", rule.Window.Class);
        Assert.True(rule.Window.UseClass);
        Assert.Equal("EpicGamesLauncher.exe", rule.Window.ProcessPath);
        Assert.True(rule.Window.UseProcessPath);

        Assert.True(rule.UseParent);
        Assert.Equal("Parent", rule.Parent.Title);
        Assert.Equal(WindowCompareTemplate.EndsWith, rule.Parent.TitleMode);
        Assert.Equal("ParentClass", rule.Parent.Class);
        Assert.True(rule.Parent.UseClass);
        Assert.Equal("parent.exe", rule.Parent.ProcessPath);
        Assert.True(rule.Parent.UseProcessPath);

        Assert.True(rule.Placement.ChangePosition);
        Assert.Equal(756, rule.Placement.X);
        Assert.Equal(357, rule.Placement.Y);
        Assert.True(rule.Placement.ChangeSize);
        Assert.Equal(1264, rule.Placement.Width);
        Assert.Equal(711, rule.Placement.Height);
        Assert.True(rule.Placement.AlwaysOnTop);
        Assert.True(rule.Placement.Borderless);

        Assert.True(rule.Hotkeys.Mute.Enabled);
        Assert.True(rule.Hotkeys.Mute.Global);
        Assert.Equal(Keys.Control | Keys.M, rule.Hotkeys.Mute.Keys);
        Assert.False(rule.Hotkeys.Sound.Enabled);
        Assert.Equal(Keys.None, rule.Hotkeys.Sound.Keys);
        Assert.True(rule.Hotkeys.Camera.Enabled);
        Assert.False(rule.Hotkeys.Camera.Global);
        Assert.Equal(Keys.Control | Keys.Shift | Keys.V, rule.Hotkeys.Camera.Keys);
    }

    [Fact]
    public void V1_rule_with_missing_texts_and_empty_id_gets_defaults()
    {
        Rule rule = RuleFileV1.Migrate(Encoding.UTF8.GetBytes(V1File))[1];

        Assert.Equal("Discord", rule.Name);
        Assert.False(rule.Active);
        Assert.Equal("", rule.Window.Title);
        Assert.Equal("", rule.Window.Class);
        Assert.Equal("", rule.Window.ProcessPath);
        Assert.NotEqual(Guid.Empty, rule.Id);
    }

    [Fact]
    public void Only_a_json_array_is_v1()
    {
        Assert.True(RuleFileV1.IsV1(Encoding.UTF8.GetBytes("  [ ]")));
        Assert.False(RuleFileV1.IsV1(RuleFile.Serialize([])));
    }

    [Fact]
    public void Upgrading_a_v1_file_rewrites_it_and_keeps_a_backup()
    {
        string path = Path.Combine(directory, "data.dat");
        File.WriteAllText(path, V1File);

        RuleFileV1.UpgradeFile(path);

        Assert.Equal(V1File, File.ReadAllText(Path.Combine(directory, RuleFileV1.BackupFileName)));
        List<Rule> rules = RuleFile.Deserialize(File.ReadAllBytes(path));
        Assert.Equal(["Epic Games", "Discord"], rules.Select(rule => rule.Name));
    }

    [Fact]
    public void Upgrading_a_current_file_changes_nothing()
    {
        string path = Path.Combine(directory, "data.dat");
        byte[] current = RuleFile.Serialize([new Rule { Name = "Steam" }]);
        File.WriteAllBytes(path, current);

        RuleFileV1.UpgradeFile(path);

        Assert.Equal(current, File.ReadAllBytes(path));
        Assert.False(File.Exists(Path.Combine(directory, RuleFileV1.BackupFileName)));
    }

    [Fact]
    public void Current_format_round_trips_a_rule()
    {
        Rule rule = RuleFileV1.Migrate(Encoding.UTF8.GetBytes(V1File))[0];

        Rule loaded = Assert.Single(RuleFile.Deserialize(RuleFile.Serialize([rule])));

        Assert.Equal(
            System.Text.Json.JsonSerializer.Serialize(rule),
            System.Text.Json.JsonSerializer.Serialize(loaded));
    }

    [Fact]
    public void Unknown_version_is_rejected()
    {
        Assert.Throws<InvalidDataException>(() => RuleFile.Deserialize(Encoding.UTF8.GetBytes("""{ "Version": 3, "Rules": [] }""")));
    }
}
