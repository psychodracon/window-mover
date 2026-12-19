using WindowMover.Localization;

namespace WindowMover.Forms;

/// <summary>
/// Records key combinations into read-only text boxes. Click a recorder's button, press the keys, and
/// click it again to finish. While recording, Esc puts back the value from before, Backspace clears
/// it, and lone modifier or Windows keys are ignored. One recorder of a group records at a time.
/// </summary>
internal sealed class HotkeyRecorders
{
    private sealed record Recorder(Button Button, TextBox TextBox, Func<Keys> Get, Action<Keys> Set);

    private static readonly KeysConverter keysConverter = new KeysConverter();

    private readonly List<Recorder> recorders = new List<Recorder>();
    private Recorder? active;
    private Keys valueBeforeRecording;

    /// <summary>Raised when one starts recording; global hotkeys should be off until <see cref="RecordingStopped"/>.</summary>
    public event EventHandler? RecordingStarted;
    public event EventHandler? RecordingStopped;

    public void Add(Button button, TextBox textBox, Func<Keys> get, Action<Keys> set)
    {
        Recorder recorder = new Recorder(button, textBox, get, set);
        recorders.Add(recorder);
        Show(recorder, get());

        button.Click += (_, _) =>
        {
            if (active == recorder)
                Stop();
            else
                Start(recorder);
        };
        button.KeyDown += (_, e) => OnKeyDown(recorder, e);
        button.Leave += (_, _) =>
        {
            if (active == recorder)
                Stop();
        };
    }

    /// <summary>Ends recording, if one is recording.</summary>
    public void Stop()
    {
        if (active == null)
            return;

        active.Button.Text = JsonStringLocalizer.Instance.GetString("buttons.record", "Register");
        active = null;
        RecordingStopped?.Invoke(this, EventArgs.Empty);
    }

    private void Start(Recorder recorder)
    {
        Stop();
        active = recorder;
        valueBeforeRecording = recorder.Get();
        recorder.Button.Text = JsonStringLocalizer.Instance.GetString("buttons.finish", "Finish");
        RecordingStarted?.Invoke(this, EventArgs.Empty);
    }

    private void OnKeyDown(Recorder recorder, KeyEventArgs e)
    {
        if (active != recorder)
            return;

        e.Handled = true;
        e.SuppressKeyPress = true;

        switch (e.KeyCode)
        {
            case Keys.Escape:
                Record(recorder, valueBeforeRecording);
                Stop();
                break;
            case Keys.Back:
                Record(recorder, Keys.None);
                Stop();
                break;
            case Keys.ControlKey or Keys.ShiftKey or Keys.Menu or Keys.LWin or Keys.RWin:
                break;
            default:
                Record(recorder, e.KeyData);
                break;
        }
    }

    private static void Record(Recorder recorder, Keys keys)
    {
        recorder.Set(keys);
        Show(recorder, keys);
    }

    private static void Show(Recorder recorder, Keys keys)
    {
        recorder.TextBox.Text = keysConverter.ConvertToString(keys) ?? "";
    }
}
