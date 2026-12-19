using System.ComponentModel;
using WindowMover.Classes;

namespace WindowMover.Forms;

using Classes.Managers;
using Classes.Wrappers;
using WindowMover.Localization;
using WindowMover.TaskDialogs;

public partial class WindowHandlerForm : LocalizedForm
{
    public EditorMode editorMode;
    private Desktop desktop;
    private HotkeyRecorders hotkeyRecorders = new HotkeyRecorders();

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DialogResult result { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Rule item { get; set; }

    private JsonStringLocalizer localizer = JsonStringLocalizer.Instance;

    private nint LastWindow = nint.Zero;

    public WindowHandlerForm(Desktop desktop, MeetingHotkeys meetingHotkeys, EditorMode editorMode, Rule? item = null)
    {
        this.desktop = desktop;

        this.editorMode = editorMode;

        InitializeComponent();
        LocalizeControls();

        if (editorMode == EditorMode.Edit && item != null)
        {
            this.Text = localizer.GetString("views.editRule", "Edit rule");
            this.item = Helpers.DeepCopy(item);
        }
        else
        {
            this.Text = localizer.GetString("views.addRule", "Add new rule");
            this.item = new Rule();
        }

        hotkeyRecorders.RecordingStarted += (_, _) => meetingHotkeys.Suspend();
        hotkeyRecorders.RecordingStopped += (_, _) => meetingHotkeys.Resume();
        FormClosing += (_, _) => hotkeyRecorders.Stop();

        //DataSource    
        cbWindowTitle.DropDownStyle = ComboBoxStyle.DropDownList;
        cbWindowTitle.DisplayMember = "Key";
        cbWindowTitle.ValueMember = "Value";
        cbWindowTitle.DataSource = new BindingSource(Dictionaries.windowCompareTemplateDictionary, "");

        cbParentWindowTitle.DropDownStyle = ComboBoxStyle.DropDownList;
        cbParentWindowTitle.DisplayMember = "Key";
        cbParentWindowTitle.ValueMember = "Value";
        cbParentWindowTitle.DataSource = new BindingSource(Dictionaries.windowCompareTemplateDictionary, "");

        //Binding
        Rule rule = this.item;
        tbHandlerName.DataBindings.Add(new Binding("Text", rule, nameof(Rule.Name)));

        BindCriteria(rule.Window, tbWindowTitle, cbWindowTitle, tbWindowClass, chkWindowClass, tbProcessName, chkProcessName);
        chkParent.DataBindings.Add(new Binding("Checked", rule, nameof(Rule.UseParent)));
        BindCriteria(rule.Parent, tbParentWindowTitle, cbParentWindowTitle, tbParentWindowClass, chkParentWindowClass, tbParentProcessName, chkParentProcessName);

        Placement placement = rule.Placement;
        // A value saved before the inputs had limits would make the bindings throw.
        placement.X = (int)Math.Clamp(placement.X, nudPositionX.Minimum, nudPositionX.Maximum);
        placement.Y = (int)Math.Clamp(placement.Y, nudPositionY.Minimum, nudPositionY.Maximum);
        placement.Width = (int)Math.Clamp(placement.Width, nudWidth.Minimum, nudWidth.Maximum);
        placement.Height = (int)Math.Clamp(placement.Height, nudHeight.Minimum, nudHeight.Maximum);
        chkSetPosition.DataBindings.Add(new Binding("Checked", placement, nameof(Placement.ChangePosition)));
        BindNumber(nudPositionX, placement, nameof(Placement.X));
        BindNumber(nudPositionY, placement, nameof(Placement.Y));
        chkSetSize.DataBindings.Add(new Binding("Checked", placement, nameof(Placement.ChangeSize)));
        BindNumber(nudWidth, placement, nameof(Placement.Width));
        BindNumber(nudHeight, placement, nameof(Placement.Height));
        chkAlwaysOnTop.DataBindings.Add(new Binding("Checked", placement, nameof(Placement.AlwaysOnTop)));
        chkBorderless.DataBindings.Add(new Binding("Checked", placement, nameof(Placement.Borderless)));

        BindToggle(rule.Hotkeys.Mute, chkToggleMute, chkToggleMuteGlobal, btnRegisterToggleMute, tbToggleMuteHotkey);
        BindToggle(rule.Hotkeys.Sound, chkToggleSound, chkToggleSoundGlobal, btnRegisterToggleSound, tbToggleSoundHotkey);
        BindToggle(rule.Hotkeys.Camera, chkToggleCamera, chkToggleCameraGlobal, btnRegisterToggleCamera, tbToggleCameraHotkey);

        pictureBox.MouseDown += pictureBox_MouseDown;
        pictureBox.MouseUp += pictureBox_MouseUp;
        pictureBox.MouseMove += pictureBox_MouseMove;
    }

    private static void BindCriteria(Criteria criteria, TextBox title, ComboBox titleMode, TextBox windowClass, CheckBox useClass, TextBox processPath, CheckBox useProcessPath)
    {
        title.DataBindings.Add(new Binding("Text", criteria, nameof(Criteria.Title)));
        titleMode.DataBindings.Add(new Binding("SelectedValue", criteria, nameof(Criteria.TitleMode)));
        windowClass.DataBindings.Add(new Binding("Text", criteria, nameof(Criteria.Class)));
        useClass.DataBindings.Add(new Binding("Checked", criteria, nameof(Criteria.UseClass)));
        processPath.DataBindings.Add(new Binding("Text", criteria, nameof(Criteria.ProcessPath)));
        useProcessPath.DataBindings.Add(new Binding("Checked", criteria, nameof(Criteria.UseProcessPath)));
    }

    private static void BindNumber(NumericUpDown input, Placement placement, string property)
    {
        input.DataBindings.Add(new Binding("Value", placement, property, true, DataSourceUpdateMode.OnPropertyChanged));
    }

    /// <summary>Puts a window's bounds into the position and size inputs.</summary>
    private void ShowBounds(Rectangle bounds)
    {
        nudPositionX.Value = Math.Clamp(bounds.X, nudPositionX.Minimum, nudPositionX.Maximum);
        nudPositionY.Value = Math.Clamp(bounds.Y, nudPositionY.Minimum, nudPositionY.Maximum);
        nudWidth.Value = Math.Clamp(bounds.Width, nudWidth.Minimum, nudWidth.Maximum);
        nudHeight.Value = Math.Clamp(bounds.Height, nudHeight.Minimum, nudHeight.Maximum);
    }

    /// <summary>The windows the rule as edited matches now, leaving out this app's own.</summary>
    private List<Window> CurrentMatches()
    {
        string ownPath = Environment.ProcessPath ?? "";
        return RuleMatcher.FindMatches(item, desktop.Snapshot())
            .Where(window => !string.Equals(window.ProcessPath, ownPath, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }

    private void ShowNoMatches()
    {
        InformationalDialog.Create(localizer.GetString("dialogs.noMatchingWindows.title", "Rule test"),
            localizer.GetString("dialogs.noMatchingWindows.message", "No open window matches this rule."),
            localizer.GetString("dialogs.noMatchingWindows.okText", "OK"), this);
    }

    private void btnTest_Click(object? sender, EventArgs e)
    {
        List<Window> matches = CurrentMatches();
        if (matches.Count == 0)
            ShowNoMatches();
        else
            WindowOutline.Flash(matches.Select(window => window.Bounds), TimeSpan.FromSeconds(2));
    }

    private void btnUseCurrentPosition_Click(object? sender, EventArgs e)
    {
        if (CurrentMatches().FirstOrDefault() is { } window)
            ShowBounds(window.Bounds);
        else
            ShowNoMatches();
    }

    private void BindToggle(MeetingToggle toggle, CheckBox enabled, CheckBox global, Button record, TextBox keys)
    {
        enabled.DataBindings.Add(new Binding("Checked", toggle, nameof(MeetingToggle.Enabled)));
        global.DataBindings.Add(new Binding("Checked", toggle, nameof(MeetingToggle.Global)));
        hotkeyRecorders.Add(record, keys, () => toggle.Keys, value => toggle.Keys = value);
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (String.IsNullOrWhiteSpace(item.Name))
            item.Name = localizer.GetString("others.rule", "Rule");

        DialogResult = DialogResult.OK;
        this.Close();
    }

    private void btnCancel_Click(object sender, EventArgs e)
    {
        DialogResult = DialogResult.Cancel;
        this.Close();
    }

    private void ShowInvertRectTracker(nint hWnd)
    {
        if (hWnd == nint.Zero || desktop.Describe(hWnd) is not { } window)
            return;

        const int SM_CXBORDER = 5;
        nint dc = WinApiWrapper.GetWindowDC(hWnd);

        GdiApiWrapper.SetROP2(dc, (int)GdiApiWrapper.RopMode.R2_NOT);

        Color color = Color.FromArgb(0, 255, 0);
        nint Pen = GdiApiWrapper.CreatePen((int)GdiApiWrapper.PenStyles.PS_INSIDEFRAME, 3 * WinApiWrapper.GetSystemMetrics(SM_CXBORDER), (uint)color.ToArgb());

        nint OldPen = GdiApiWrapper.SelectObject(dc, Pen);
        nint OldBrush = GdiApiWrapper.SelectObject(dc, GdiApiWrapper.GetStockObject((int)GdiApiWrapper.StockObjects.NULL_BRUSH));
        GdiApiWrapper.Rectangle(dc, 0, 0, window.Bounds.Width, window.Bounds.Height);

        GdiApiWrapper.SelectObject(dc, OldBrush);
        GdiApiWrapper.SelectObject(dc, OldPen);

        WinApiWrapper.ReleaseDC(hWnd, dc);
        GdiApiWrapper.DeleteObject(Pen);
    }

    private void DisplayWindowInfo(nint hWnd)
    {
        if (hWnd == nint.Zero || desktop.Describe(hWnd) is not { } window)
            return;

        tbWindowTitle.Text = item.Window.Title = window.Caption;
        tbWindowClass.Text = item.Window.Class = window.Class;
        tbProcessName.Text = item.Window.ProcessPath = window.ProcessPath;

        ShowBounds(window.Bounds);

        tbParentWindowTitle.Text = item.Parent.Title = window.Parent?.Caption ?? "";
        tbParentWindowClass.Text = item.Parent.Class = window.Parent?.Class ?? "";
        tbParentProcessName.Text = item.Parent.ProcessPath = window.Parent?.ProcessPath ?? "";
    }

    private void pictureBox_MouseDown(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left)
        {
            Cursor = Cursors.Cross;
        }
    }

    private void pictureBox_MouseMove(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (Cursor != Cursors.Default)
        {
            // Hold Ctrl to pick a child window instead of the top-level window.
            nint FoundWindow = desktop.WindowAt(Cursor.Position, deepest: ModifierKeys.HasFlag(Keys.Control));

            if (Control.FromHandle(FoundWindow) == null)
            {
                if (FoundWindow != LastWindow)
                {
                    ShowInvertRectTracker(LastWindow);
                    LastWindow = FoundWindow;
                    ShowInvertRectTracker(LastWindow);
                }
                DisplayWindowInfo(LastWindow);
            }
        }
    }

    private void pictureBox_MouseUp(object? sender, System.Windows.Forms.MouseEventArgs e)
    {
        if (Cursor != Cursors.Default)
        {
            ShowInvertRectTracker(LastWindow);
            LastWindow = nint.Zero;

            Cursor = Cursors.Default;
        }
    }
}
