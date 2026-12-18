using System.ComponentModel;
using WindowMover.Classes;

namespace WindowMover.Forms;

using Classes.Managers;
using Classes.Wrappers;
using WindowMover.Localization;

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
            this.Text = localizer.GetString("views.editHandle", "Edit handle");
            this.item = Helpers.DeepCopy(item);
        }
        else
        {
            this.Text = localizer.GetString("views.addHandle", "Add new handle");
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
        chkSetPosition.DataBindings.Add(new Binding("Checked", placement, nameof(Placement.ChangePosition)));
        tbPositionX.DataBindings.Add(new Binding("Text", placement, nameof(Placement.X)));
        tbPositionY.DataBindings.Add(new Binding("Text", placement, nameof(Placement.Y)));
        chkSetSize.DataBindings.Add(new Binding("Checked", placement, nameof(Placement.ChangeSize)));
        tbSizeX.DataBindings.Add(new Binding("Text", placement, nameof(Placement.Width)));
        tbSizeY.DataBindings.Add(new Binding("Text", placement, nameof(Placement.Height)));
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

    private void BindToggle(MeetingToggle toggle, CheckBox enabled, CheckBox global, Button record, TextBox keys)
    {
        enabled.DataBindings.Add(new Binding("Checked", toggle, nameof(MeetingToggle.Enabled)));
        global.DataBindings.Add(new Binding("Checked", toggle, nameof(MeetingToggle.Global)));
        hotkeyRecorders.Add(record, keys, () => toggle.Keys, value => toggle.Keys = value);
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        if (String.IsNullOrWhiteSpace(item.Name))
            item.Name = "Handle";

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

        item.Placement.X = window.Bounds.X;
        item.Placement.Y = window.Bounds.Y;
        item.Placement.Width = window.Bounds.Width;
        item.Placement.Height = window.Bounds.Height;

        tbPositionX.Text = item.Placement.X.ToString();
        tbPositionY.Text = item.Placement.Y.ToString();
        tbSizeX.Text = item.Placement.Width.ToString();
        tbSizeY.Text = item.Placement.Height.ToString();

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
