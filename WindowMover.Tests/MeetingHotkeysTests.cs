using WindowMover.Classes;

namespace WindowMover.Tests;

public class KeyStrokesTests
{
    [Theory]
    [InlineData(Keys.Control | Keys.M, "^m")]
    [InlineData(Keys.Control | Keys.Shift | Keys.M, "^+m")]
    [InlineData(Keys.Alt | Keys.D5, "%5")]
    [InlineData(Keys.Control | Keys.Alt | Keys.Shift | Keys.Z, "^%+z")]
    [InlineData(Keys.F5, "{F5}")]
    [InlineData(Keys.Control | Keys.F12, "^{F12}")]
    [InlineData(Keys.Control | Keys.Space, "^ ")]
    [InlineData(Keys.NumPad3, "3")]
    [InlineData(Keys.Shift | Keys.Up, "+{UP}")]
    [InlineData(Keys.Control | Keys.Add, "^{ADD}")]
    public void Key_combination_becomes_send_keys_text(Keys keys, string expected)
    {
        Assert.Equal(expected, KeyStrokes.ToSendKeys(keys));
    }

    [Theory]
    [InlineData(Keys.None)]
    [InlineData(Keys.Control | Keys.ControlKey)]
    [InlineData(Keys.VolumeMute)]
    public void Key_without_send_keys_form_gives_empty_text(Keys keys)
    {
        Assert.Equal("", KeyStrokes.ToSendKeys(keys));
    }
}

public class MeetingHotkeysTests
{
    private const nint Foreground = 99;

    private static Window MakeWindow(string caption, nint handle, string processPath = @"C:\Apps\app.exe")
    {
        return new Window(handle, caption, "AppClass", processPath, new Rectangle(0, 0, 100, 100));
    }

    private static Rule MuteRule(string title, Keys keys, bool global = false, bool enabled = true)
    {
        Rule rule = new Rule { Window = { Title = title, TitleMode = WindowCompareTemplate.Match } };
        rule.Hotkeys.Mute = new MeetingToggle { Enabled = enabled, Keys = keys, Global = global };
        return rule;
    }

    [Fact]
    public void Shortcut_goes_to_the_matched_window_and_focus_comes_back()
    {
        IReadOnlyList<HotkeyStep> steps = MeetingHotkeys.Plan(HotkeyType.ToggleMute,
            [MuteRule("Zoom Meeting", Keys.Alt | Keys.A)], [MakeWindow("Zoom Meeting", 5)], Foreground, teamsSupport: false);

        Assert.Equal<HotkeyStep>([new ActivateWindow(5), new SendKeyStroke("%a"), new ActivateWindow(Foreground)], steps);
    }

    [Fact]
    public void Global_shortcut_is_sent_without_changing_focus()
    {
        IReadOnlyList<HotkeyStep> steps = MeetingHotkeys.Plan(HotkeyType.ToggleMute,
            [MuteRule("Discord", Keys.Control | Keys.Shift | Keys.M, global: true)], [MakeWindow("Discord", 5)], Foreground, teamsSupport: false);

        Assert.Equal<HotkeyStep>([new SendKeyStroke("^+m")], steps);
    }

    [Fact]
    public void Only_rules_with_that_toggle_ticked_take_part()
    {
        Rule unticked = MuteRule("Zoom Meeting", Keys.Alt | Keys.A, enabled: false);
        unticked.Hotkeys.Camera.Enabled = true;

        Assert.Empty(MeetingHotkeys.Plan(HotkeyType.ToggleMute, [unticked], [MakeWindow("Zoom Meeting", 5)], Foreground, teamsSupport: false));
        Assert.Empty(MeetingHotkeys.Plan(HotkeyType.ToggleSound, [MuteRule("Zoom Meeting", Keys.Alt | Keys.A)], [MakeWindow("Zoom Meeting", 5)], Foreground, teamsSupport: false));
    }

    [Fact]
    public void Inactive_rules_unmatched_rules_and_unsendable_keys_are_skipped()
    {
        Rule inactive = MuteRule("Zoom Meeting", Keys.Alt | Keys.A);
        inactive.Active = false;

        Assert.Empty(MeetingHotkeys.Plan(HotkeyType.ToggleMute,
            [inactive, MuteRule("Slack", Keys.Alt | Keys.A), MuteRule("Zoom Meeting", Keys.VolumeMute)],
            [MakeWindow("Zoom Meeting", 5)], Foreground, teamsSupport: false));
    }

    [Fact]
    public void Only_the_first_matching_window_of_a_rule_gets_the_shortcut()
    {
        IReadOnlyList<HotkeyStep> steps = MeetingHotkeys.Plan(HotkeyType.ToggleMute,
            [MuteRule("Zoom Meeting", Keys.Alt | Keys.A)], [MakeWindow("Zoom Meeting", 5), MakeWindow("Zoom Meeting", 6)], Foreground, teamsSupport: false);

        Assert.Equal(new ActivateWindow(5), steps[0]);
        Assert.Equal(3, steps.Count);
    }

    [Theory]
    [InlineData(HotkeyType.ToggleMute, "microphone-button")]
    [InlineData(HotkeyType.ToggleCamera, "video-button")]
    public void Teams_button_is_pressed_in_teams_windows_when_supported(HotkeyType hotkey, string button)
    {
        Window teams = MakeWindow("Meeting", 7, @"C:\Program Files\WindowsApps\MSTeams\ms-teams.exe");

        IReadOnlyList<HotkeyStep> steps = MeetingHotkeys.Plan(hotkey, [], [teams, MakeWindow("Other", 8)], Foreground, teamsSupport: true);

        PressTeamsButton press = Assert.IsType<PressTeamsButton>(steps[0]);
        Assert.Equal([(nint)7], press.Windows);
        Assert.Equal(button, press.AutomationId);
        Assert.Equal(new ActivateWindow(Foreground), steps[1]);
    }

    [Fact]
    public void Teams_is_left_alone_without_support_or_for_sound()
    {
        Window teams = MakeWindow("Meeting", 7, @"C:\Apps\ms-teams.exe");

        Assert.Empty(MeetingHotkeys.Plan(HotkeyType.ToggleMute, [], [teams], Foreground, teamsSupport: false));
        Assert.Empty(MeetingHotkeys.Plan(HotkeyType.ToggleSound, [], [teams], Foreground, teamsSupport: true));
    }
}
