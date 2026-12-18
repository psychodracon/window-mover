using System.Text;

namespace WindowMover.Classes;

/// <summary>Turns a recorded key combination into the text <see cref="SendKeys"/> sends.</summary>
public static class KeyStrokes
{
    /// <summary>The SendKeys text, or empty if the key cannot be sent this way.</summary>
    public static string ToSendKeys(Keys keys)
    {
        string key = KeyText(keys & Keys.KeyCode);
        if (key == "")
            return "";

        StringBuilder text = new StringBuilder();
        if (keys.HasFlag(Keys.Control))
            text.Append('^');
        if (keys.HasFlag(Keys.Alt))
            text.Append('%');
        if (keys.HasFlag(Keys.Shift))
            text.Append('+');
        return text.Append(key).ToString();
    }

    private static string KeyText(Keys code)
    {
        return code switch
        {
            // Lower case: an upper-case letter makes SendKeys add Shift.
            >= Keys.A and <= Keys.Z => ((char)('a' + (code - Keys.A))).ToString(),
            >= Keys.D0 and <= Keys.D9 => ((char)('0' + (code - Keys.D0))).ToString(),
            >= Keys.NumPad0 and <= Keys.NumPad9 => ((char)('0' + (code - Keys.NumPad0))).ToString(),
            >= Keys.F1 and <= Keys.F16 => "{F" + (code - Keys.F1 + 1) + "}",
            Keys.Space => " ",
            Keys.Enter => "{ENTER}",
            Keys.Tab => "{TAB}",
            Keys.Escape => "{ESC}",
            Keys.Back => "{BACKSPACE}",
            Keys.Delete => "{DELETE}",
            Keys.Insert => "{INSERT}",
            Keys.Home => "{HOME}",
            Keys.End => "{END}",
            Keys.PageUp => "{PGUP}",
            Keys.PageDown => "{PGDN}",
            Keys.Up => "{UP}",
            Keys.Down => "{DOWN}",
            Keys.Left => "{LEFT}",
            Keys.Right => "{RIGHT}",
            Keys.Add => "{ADD}",
            Keys.Subtract => "{SUBTRACT}",
            Keys.Multiply => "{MULTIPLY}",
            Keys.Divide => "{DIVIDE}",
            _ => "",
        };
    }
}
