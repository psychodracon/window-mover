namespace WindowMover.Forms;

/// <summary>A red frame drawn around a screen area for a moment; clicks go through it.</summary>
public sealed class WindowOutline : Form
{
    private const int FrameWidth = 4;
    private const int WS_EX_LAYERED = 0x00080000;
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;

    private readonly System.Windows.Forms.Timer closeTimer = new System.Windows.Forms.Timer();

    private WindowOutline(Rectangle bounds, TimeSpan duration)
    {
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        TopMost = true;
        StartPosition = FormStartPosition.Manual;
        Bounds = bounds;
        BackColor = Color.Magenta;
        TransparencyKey = Color.Magenta;

        closeTimer.Interval = (int)duration.TotalMilliseconds;
        closeTimer.Tick += (_, _) => Close();
    }

    /// <summary>Outlines each area for <paramref name="duration"/>.</summary>
    public static void Flash(IEnumerable<Rectangle> areas, TimeSpan duration)
    {
        foreach (Rectangle area in areas)
        {
            WindowOutline outline = new WindowOutline(area, duration);
            outline.FormClosed += (_, _) => outline.Dispose();
            outline.Show();
            outline.closeTimer.Start();
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            CreateParams createParams = base.CreateParams;
            createParams.ExStyle |= WS_EX_LAYERED | WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return createParams;
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using Pen pen = new Pen(Color.Red, FrameWidth) { Alignment = System.Drawing.Drawing2D.PenAlignment.Inset };
        e.Graphics.DrawRectangle(pen, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            closeTimer.Dispose();
        base.Dispose(disposing);
    }
}
