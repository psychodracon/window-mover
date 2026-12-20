using WindowMover.Classes.Managers;
using WindowMover.Classes.Wrappers.Enums;
using WindowMover.UIAutomation.Library;

namespace WindowMover.Classes;

/// <summary>One action a meeting hotkey takes; see <see cref="MeetingHotkeys.Plan"/>.</summary>
public abstract record HotkeyStep;

/// <summary>Presses a Teams button in the first of these windows that has it.</summary>
public sealed record PressTeamsButton(IReadOnlyList<nint> Windows, string AutomationId) : HotkeyStep;

public sealed record ActivateWindow(nint Handle) : HotkeyStep;

/// <summary>Sends keys, in <see cref="SendKeys"/> syntax, to the foreground window.</summary>
public sealed record SendKeyStroke(string Keys) : HotkeyStep;

/// <summary>
/// The global meeting hotkeys (mute, sound, camera). When one is pressed, every active rule with that
/// toggle sends the app's own shortcut to its first matching window, then focus goes back to the
/// window you were in. With Teams support on, the new Teams' microphone and camera buttons are
/// pressed as well.
/// </summary>
/// <remarks>
/// <see cref="Register"/>, <see cref="Suspend"/> and <see cref="Resume"/> are called on the UI thread.
/// A press is handled on a worker thread, one at a time; presses during one are dropped.
/// </remarks>
public sealed class MeetingHotkeys : IDisposable
{
    private const string TeamsProcess = "ms-teams.exe";

    private readonly Desktop desktop;
    private readonly RuleList ruleList;
    private readonly AutomationClient teams;

    private readonly Dictionary<int, HotkeyType> registeredIds = new Dictionary<int, HotkeyType>();
    private Dictionary<HotkeyType, Keys> globalKeys = new Dictionary<HotkeyType, Keys>();
    private bool suspended;
    private int busy;

    public MeetingHotkeys(Desktop desktop, RuleList ruleList, AutomationClient teams)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;
        this.teams = teams;
        HotkeyHandler.HotkeyPressed += OnHotkeyPressed;
    }

    /// <summary>Registers the global hotkeys from the settings, replacing earlier ones, and ends a suspension.</summary>
    public void Register(Settings settings)
    {
        globalKeys = new Dictionary<HotkeyType, Keys>
        {
            [HotkeyType.ToggleMute] = settings.ToggleMuteHotkey,
            [HotkeyType.ToggleSound] = settings.ToggleSoundHotkey,
            [HotkeyType.ToggleCamera] = settings.ToggleCameraHotkey,
        };
        suspended = false;
        UnregisterAll();
        RegisterAll();
    }

    /// <summary>
    /// Turns the global hotkeys off until <see cref="Resume"/>, so a key combination being recorded
    /// reaches the form instead of triggering one.
    /// </summary>
    public void Suspend()
    {
        suspended = true;
        UnregisterAll();
    }

    public void Resume()
    {
        if (!suspended)
            return;
        suspended = false;
        RegisterAll();
    }

    public void Dispose()
    {
        HotkeyHandler.HotkeyPressed -= OnHotkeyPressed;
        UnregisterAll();
    }

    /// <summary>The steps a press of <paramref name="hotkey"/> takes, from plain data.</summary>
    public static IReadOnlyList<HotkeyStep> Plan(HotkeyType hotkey, IEnumerable<Rule> rules, IReadOnlyList<Window> snapshot, nint foregroundWindow, bool teamsSupport)
    {
        List<HotkeyStep> steps = new List<HotkeyStep>();

        string? teamsButton = hotkey switch
        {
            HotkeyType.ToggleMute => "microphone-button",
            HotkeyType.ToggleCamera => "video-button",
            _ => null,
        };
        if (teamsSupport && teamsButton != null)
        {
            List<nint> teamsWindows = snapshot
                .Where(window => window.ProcessPath.Contains(TeamsProcess, StringComparison.OrdinalIgnoreCase))
                .Select(window => window.Handle)
                .ToList();
            if (teamsWindows.Count > 0)
            {
                steps.Add(new PressTeamsButton(teamsWindows, teamsButton));
                steps.Add(new ActivateWindow(foregroundWindow));
            }
        }

        foreach (Rule rule in rules.Where(rule => rule.Active))
        {
            if (rule.Hotkeys.For(hotkey) is not { Enabled: true } toggle)
                continue;

            string keys = KeyStrokes.ToSendKeys(toggle.Keys);
            if (keys == "" || RuleMatcher.FindMatches(rule, snapshot).FirstOrDefault() is not { } window)
                continue;

            if (toggle.Global)
            {
                steps.Add(new SendKeyStroke(keys));
            }
            else
            {
                steps.Add(new ActivateWindow(window.Handle));
                steps.Add(new SendKeyStroke(keys));
                steps.Add(new ActivateWindow(foregroundWindow));
            }
        }

        return steps;
    }

    // HotkeyHandler runs on its message thread, which also raises presses that take the lock, so
    // it is never called while holding the lock.
    private void RegisterAll()
    {
        foreach ((HotkeyType hotkey, Keys keys) in globalKeys)
        {
            if (keys == Keys.None)
                continue;
            int id = HotkeyHandler.RegisterHotKey((uint)(keys & Keys.KeyCode), ToHotkeyModifiers(keys));
            lock (registeredIds)
                registeredIds[id] = hotkey;
        }
    }

    private void UnregisterAll()
    {
        List<int> ids;
        lock (registeredIds)
        {
            ids = registeredIds.Keys.ToList();
            registeredIds.Clear();
        }
        foreach (int id in ids)
            HotkeyHandler.UnregisterHotKey(id);
    }

    private static uint ToHotkeyModifiers(Keys keys)
    {
        KeyModifiers modifiers = 0;
        if (keys.HasFlag(Keys.Alt))
            modifiers |= KeyModifiers.Alt;
        if (keys.HasFlag(Keys.Control))
            modifiers |= KeyModifiers.Control;
        if (keys.HasFlag(Keys.Shift))
            modifiers |= KeyModifiers.Shift;
        return (uint)modifiers;
    }

    private void OnHotkeyPressed(object? sender, HotkeyEventArgs e)
    {
        HotkeyType hotkey;
        lock (registeredIds)
        {
            if (!registeredIds.TryGetValue(e.Message.WParam.ToInt32(), out hotkey))
                return;
        }

        if (Interlocked.Exchange(ref busy, 1) != 0)
            return;

        Task.Run(() =>
        {
            try
            {
                HandlePress(e, hotkey);
            }
            catch (Exception exception)
            {
                Console.WriteLine(exception.Message);
            }
            finally
            {
                Volatile.Write(ref busy, 0);
            }
        });
    }

    private void HandlePress(HotkeyEventArgs e, HotkeyType hotkey)
    {
        // The app's shortcut would otherwise arrive combined with the global hotkey's keys still held.
        if (!WaitForRelease(e.Key, e.Modifiers))
            return;

        nint foregroundWindow = desktop.GetForegroundWindow();
        IReadOnlyList<HotkeyStep> steps = Plan(hotkey, ruleList.GetRules(), desktop.Snapshot(), foregroundWindow, Settings.Instance.SupportMSTeams);

        foreach (HotkeyStep step in steps)
        {
            switch (step)
            {
                case PressTeamsButton press:
                    foreach (nint window in press.Windows)
                    {
                        if (teams.Invoke(window, press.AutomationId))
                            break;
                    }
                    break;
                case ActivateWindow activate:
                    desktop.Activate(activate.Handle);
                    break;
                case SendKeyStroke send:
                    SendKeys.SendWait(send.Keys);
                    SendKeys.Flush();
                    break;
            }
        }
    }

    private static bool WaitForRelease(Keys key, KeyModifiers modifiers)
    {
        List<int> virtualKeys = new List<int> { (int)(key & Keys.KeyCode) };
        if (modifiers.HasFlag(KeyModifiers.Shift))
            virtualKeys.Add((int)VKeys.SHIFT);
        if (modifiers.HasFlag(KeyModifiers.Control))
            virtualKeys.Add((int)VKeys.CONTROL);
        if (modifiers.HasFlag(KeyModifiers.Alt))
            virtualKeys.Add((int)VKeys.MENU);

        for (int attempt = 0; attempt < 4; attempt++)
        {
            if (!virtualKeys.Any(IsKeyDown))
                return true;
            Thread.Sleep(100);
        }
        return false;
    }

    private static bool IsKeyDown(int virtualKey)
    {
        return (WinApiWrapper.GetAsyncKeyState(virtualKey) & 0x8000) != 0;
    }
}
