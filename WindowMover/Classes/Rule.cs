using WindowMover.Classes.Managers;

namespace WindowMover.Classes;

/// <summary>
/// A saved instruction that picks windows by its criteria and moves, resizes or restyles them, or
/// sends meeting hotkeys to them. Saved in <c>data.dat</c> through <see cref="RuleFile"/>.
/// </summary>
public sealed class Rule
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public bool Active { get; set; } = true;

    /// <summary>What the window itself must look like.</summary>
    public Criteria Window { get; set; } = new Criteria();

    /// <summary>Whether <see cref="Parent"/> is checked for windows that have a parent.</summary>
    public bool UseParent { get; set; }
    public Criteria Parent { get; set; } = new Criteria();

    public Placement Placement { get; set; } = new Placement();
    public MeetingToggles Hotkeys { get; set; } = new MeetingToggles();
}

/// <summary>
/// The texts a window is compared against. An empty text, or one whose Use flag is off, is not
/// checked; see <see cref="RuleMatcher"/>.
/// </summary>
public sealed class Criteria
{
    public string Title { get; set; } = "";
    public WindowCompareTemplate TitleMode { get; set; }
    public string Class { get; set; } = "";
    public bool UseClass { get; set; }
    public string ProcessPath { get; set; } = "";
    public bool UseProcessPath { get; set; }
}

/// <summary>Where a matched window goes and how it is styled; see <see cref="Positioning"/>.</summary>
public sealed class Placement
{
    public bool ChangePosition { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public bool ChangeSize { get; set; }
    public int Width { get; set; }
    public int Height { get; set; }
    public bool AlwaysOnTop { get; set; }
    public bool Borderless { get; set; }
}

/// <summary>The app's own shortcut a global meeting hotkey sends to a matched window.</summary>
public sealed class MeetingToggle
{
    public bool Enabled { get; set; }
    public Keys Keys { get; set; }

    /// <summary>Sends the shortcut without bringing the window to the front first.</summary>
    public bool Global { get; set; }
}

public sealed class MeetingToggles
{
    public MeetingToggle Mute { get; set; } = new MeetingToggle();
    public MeetingToggle Sound { get; set; } = new MeetingToggle();
    public MeetingToggle Camera { get; set; } = new MeetingToggle();

    /// <summary>The toggle for a global hotkey, or null for <see cref="HotkeyType.None"/>.</summary>
    public MeetingToggle? For(HotkeyType hotkey)
    {
        return hotkey switch
        {
            HotkeyType.ToggleMute => Mute,
            HotkeyType.ToggleSound => Sound,
            HotkeyType.ToggleCamera => Camera,
            _ => null,
        };
    }
}

[Serializable]
class RuleExistsException : Exception
{
    public RuleExistsException(string ruleName)
        : base(String.Format("Handle with name: {0}, already exists!", ruleName))
    {
    }
}
