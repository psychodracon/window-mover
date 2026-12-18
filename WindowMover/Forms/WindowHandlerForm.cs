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
    private HotkeyRegistrator hotkeyRegistrator;
    private HotkeyManager hotkeyManager;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DialogResult result { get; set; }
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public WindowHandler item { get; set; }

    private JsonStringLocalizer localizer = JsonStringLocalizer.Instance;

    private nint LastWindow = nint.Zero;

    public WindowHandlerForm(Desktop desktop, HotkeyManager hotkeyManager, EditorMode editorMode, WindowHandler? item = null)
    {
        this.desktop = desktop;
        this.hotkeyManager = hotkeyManager;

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
            this.item = new WindowHandler();
        }

        hotkeyRegistrator = new HotkeyRegistrator();
        hotkeyRegistrator.PropertyChanged += HotkeyRegistrator_PropertyChanged;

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
        tbHandlerName.DataBindings.Add(new Binding("Text", this.item, "handlerName"));

        tbWindowTitle.DataBindings.Add(new Binding("Text", this.item, "windowTitle"));
        cbWindowTitle.DataBindings.Add(new Binding("SelectedValue", this.item, "windowTitleModifier"));
        tbWindowClass.DataBindings.Add(new Binding("Text", this.item, "windowClass"));
        chkWindowClass.DataBindings.Add(new Binding("Checked", this.item, "useWindowClass"));

        tbProcessName.DataBindings.Add(new Binding("Text", this.item, "processName"));
        chkProcessName.DataBindings.Add(new Binding("Checked", this.item, "useProcessName"));

        chkParent.DataBindings.Add(new Binding("Checked", this.item, "useParent"));

        tbParentWindowTitle.DataBindings.Add(new Binding("Text", this.item, "parentWindowTitle"));
        cbParentWindowTitle.DataBindings.Add(new Binding("SelectedValue", this.item, "parentWindowTitleModifier"));
        tbParentWindowClass.DataBindings.Add(new Binding("Text", this.item, "parentWindowClass"));
        chkParentWindowClass.DataBindings.Add(new Binding("Checked", this.item, "useParentWindowClass"));

        tbParentProcessName.DataBindings.Add(new Binding("Text", this.item, "parentProcessName"));
        chkParentProcessName.DataBindings.Add(new Binding("Checked", this.item, "useParentProcessName"));

        chkSetPosition.DataBindings.Add(new Binding("Checked", this.item, "changePosition"));
        tbPositionX.DataBindings.Add(new Binding("Text", this.item, "positionX"));
        tbPositionY.DataBindings.Add(new Binding("Text", this.item, "positionY"));

        chkSetSize.DataBindings.Add(new Binding("Checked", this.item, "changeSize"));
        tbSizeX.DataBindings.Add(new Binding("Text", this.item, "sizeX"));
        tbSizeY.DataBindings.Add(new Binding("Text", this.item, "sizeY"));

        chkAlwaysOnTop.DataBindings.Add(new Binding("Checked", this.item, "alwaysOnTop"));
        chkBorderless.DataBindings.Add(new Binding("Checked", this.item, "borderless"));

        chkToggleMute.DataBindings.Add(new Binding("Checked", this.item, "toggleMute"));
        chkToggleSound.DataBindings.Add(new Binding("Checked", this.item, "toggleSound"));
        chkToggleCamera.DataBindings.Add(new Binding("Checked", this.item, "toggleCamera"));

        chkToggleMuteGlobal.DataBindings.Add(new Binding("Checked", this.item, "toggleMuteIsGlobal"));
        chkToggleSoundGlobal.DataBindings.Add(new Binding("Checked", this.item, "toggleSoundIsGlobal"));
        chkToggleCameraGlobal.DataBindings.Add(new Binding("Checked", this.item, "toggleCameraIsGlobal"));

        tbToggleMuteHotkey.DataBindings.Add(new Binding("Text", this.item, "toggleMuteHotkey"));
        tbToggleSoundHotkey.DataBindings.Add(new Binding("Text", this.item, "toggleSoundHotkey"));
        tbToggleCameraHotkey.DataBindings.Add(new Binding("Text", this.item, "toggleCameraHotkey"));

        pictureBox.MouseDown += pictureBox_MouseDown;
        pictureBox.MouseUp += pictureBox_MouseUp;
        pictureBox.MouseMove += pictureBox_MouseMove;
    }

    private void btnOk_Click(object sender, EventArgs e)
    {
        item.handlerName = item.handlerName == null ? item.handlerName = "Handle" : item.handlerName;
        item.windowClass = item.windowClass == null ? item.windowClass = "" : item.windowClass;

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

        tbWindowTitle.Text = item.windowTitle = window.Caption;
        tbWindowClass.Text = item.windowClass = window.Class;
        tbProcessName.Text = item.processName = window.ProcessPath;

        item.positionX = window.Bounds.X;
        item.positionY = window.Bounds.Y;
        item.sizeX = window.Bounds.Width;
        item.sizeY = window.Bounds.Height;

        tbPositionX.Text = item.positionX.ToString();
        tbPositionY.Text = item.positionY.ToString();
        tbSizeX.Text = item.sizeX.ToString();
        tbSizeY.Text = item.sizeY.ToString();

        tbParentWindowTitle.Text = item.parentWindowTitle = window.Parent?.Caption ?? "";
        tbParentWindowClass.Text = item.parentWindowClass = window.Parent?.Class ?? "";
        tbParentProcessName.Text = item.parentProcessName = window.Parent?.ProcessPath ?? "";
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

    private void btnRegisterToggleMute_Click(object sender, EventArgs e)
    {
        this.ToggleHotKeyButton_Clicked(sender, HotkeyType.ToggleMute, tbToggleMuteHotkey);
    }

    private void btnRegisterToggleMute_KeyDown(object sender, KeyEventArgs e)
    {
        this.ToggleHotKeyButton_KeyDown(sender, e, item, "toggleMuteHotkey");
    }

    private void btnRegisterToggleSound_Click(object sender, EventArgs e)
    {
        this.ToggleHotKeyButton_Clicked(sender, HotkeyType.ToggleSound, tbToggleSoundHotkey);
    }

    private void btnRegisterToggleSound_KeyDown(object sender, KeyEventArgs e)
    {
        this.ToggleHotKeyButton_KeyDown(sender, e, item, "toggleSoundHotkey");
    }

    private void btnRegisterToggleCamera_Click(object sender, EventArgs e)
    {
        this.ToggleHotKeyButton_Clicked(sender, HotkeyType.ToggleCamera, tbToggleCameraHotkey);
    }

    private void btnRegisterToggleCamera_KeyDown(object sender, KeyEventArgs e)
    {
        this.ToggleHotKeyButton_KeyDown(sender, e, item, "toggleCameraHotkey");
    }

    private void SetActiveHotkeyType(HotkeyType hotkey)
    {
        hotkeyRegistrator.ActiveHotkeyType = hotkey;
    }

    private void HotkeyRegistrator_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(hotkeyRegistrator.ActiveHotkeyType))
        {
            string record = localizer.GetString("buttons.record", "Register");
            string finish = localizer.GetString("buttons.finish", "Finish");

            this.btnRegisterToggleMute.Text = record;
            this.btnRegisterToggleSound.Text = record;
            this.btnRegisterToggleCamera.Text = record;
            switch (hotkeyRegistrator.ActiveHotkeyType)
            {
                case HotkeyType.None:
                    break;
                case HotkeyType.ToggleMute:
                    btnRegisterToggleMute.Text = finish;
                    break;
                case HotkeyType.ToggleSound:
                    btnRegisterToggleSound.Text = finish;
                    break;
                case HotkeyType.ToggleCamera:
                    btnRegisterToggleCamera.Text = finish;
                    break;
                default:
                    break;
            }
        }
    }

    private TextBox? activeHotkeyTextBox;

    public void ToggleHotKeyButton_Clicked(object sender, HotkeyType hotkey, TextBox textBox)
    {
        hotkeyRegistrator.ActiveHotkeyType = hotkeyRegistrator.ActiveHotkeyType == hotkey ? HotkeyType.None : hotkey;
        activeHotkeyTextBox = textBox;
    }

    public void ToggleHotKeyButton_KeyDown(object sender, KeyEventArgs e, object settings, string propertyName)
    {
        if (hotkeyRegistrator.ActiveHotkeyType != HotkeyType.None && activeHotkeyTextBox != null)
            hotkeyManager.SimulateGlobalToggleHotkeyRegistration(hotkeyRegistrator.ActiveHotkeyType, SetActiveHotkeyType, activeHotkeyTextBox, e, settings, propertyName);
    }
}
