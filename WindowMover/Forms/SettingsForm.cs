using System.ComponentModel;
using WindowMover.Classes;
using WindowMover.Classes.Managers;
using WindowMover.Localization;
using WindowMover.TaskDialogs;

namespace WindowMover.Forms;

public partial class SettingsForm : LocalizedForm
{
    private Desktop desktop;
    private RuleList ruleList;
    private PositioningScheduler scheduler;
    private HotkeyRecorders hotkeyRecorders = new HotkeyRecorders();
    private MeetingHotkeys meetingHotkeys;

    private JsonStringLocalizer localizer = JsonStringLocalizer.Instance;
    public SettingsForm(Desktop desktop, RuleList ruleList, PositioningScheduler scheduler, MeetingHotkeys meetingHotkeys)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;
        this.scheduler = scheduler;
        this.meetingHotkeys = meetingHotkeys;

        InitializeComponent();

        clActive.Tag = "l10n:columns.active";
        clName.Tag = "l10n:columns.name";
        LocalizeControls();


        this.nudSetPositions.DataBindings.Add(new System.Windows.Forms.Binding("Value", Settings.Instance, "TimerSetPositionTimeout", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
        chkPeriodicPositioning.DataBindings.Add(new Binding("Checked", Settings.Instance, nameof(Settings.PeriodicPositioning), false, DataSourceUpdateMode.OnPropertyChanged));
        chkPeriodicPositioning.CheckedChanged += (_, _) => UpdateIntervalEnabled();
        UpdateIntervalEnabled();
        this.Location = Settings.Instance.WindowSettingsLocation;
        this.Size = Settings.Instance.WindowSettingsSize;

        dgVHandlers.AllowDrop = true;
        dgVHandlers.MouseDown += dgVHandlers_MouseDown;
        dgVHandlers.MouseMove += dgVHandlers_MouseMove;
        dgVHandlers.DragOver += dgVHandlers_DragOver;
        dgVHandlers.DragDrop += dgVHandlers_DragDrop;
        dgVHandlers.DragLeave += dgVHandlers_DragLeave;
        dgVHandlers.CellFormatting += dgVHandlers_CellFormatting;
        dgVHandlers.MultiSelect = false;
        dgVHandlers.AutoGenerateColumns = false;
        dgVHandlers.AllowUserToAddRows = false;
        dgVHandlers.DataSource = ruleList.Rules;

        dgVHandlers.AllowUserToResizeColumns = false;
        dgVHandlers.AllowUserToOrderColumns = false;

        clActive.DataPropertyName = nameof(Rule.Active);
        clName.DataPropertyName = nameof(Rule.Name);

        // Settings.Instance is read on each use: discarding changes on close replaces it.
        hotkeyRecorders.Add(btnRegisterToggleMute, tbToggleMuteHotkey, () => Settings.Instance.ToggleMuteHotkey, keys => Settings.Instance.ToggleMuteHotkey = keys);
        hotkeyRecorders.Add(btnRegisterToggleSound, tbToggleSoundHotkey, () => Settings.Instance.ToggleSoundHotkey, keys => Settings.Instance.ToggleSoundHotkey = keys);
        hotkeyRecorders.Add(btnRegisterToggleCamera, tbToggleCameraHotkey, () => Settings.Instance.ToggleCameraHotkey, keys => Settings.Instance.ToggleCameraHotkey = keys);
        hotkeyRecorders.RecordingStarted += (_, _) => meetingHotkeys.Suspend();
        hotkeyRecorders.RecordingStopped += (_, _) => meetingHotkeys.Resume();

        // Updates on click, so closing right away still asks to save the change.
        chkSupportMSTeams.DataBindings.Add(new Binding("Checked", Settings.Instance, nameof(Settings.SupportMSTeams), false, DataSourceUpdateMode.OnPropertyChanged));

        cbLanguages.DataBindings.Add(new Binding("SelectedValue", Settings.Instance, "Language"));

        SetupLanguagePicker();
    }

    private void SetupLanguagePicker()
    {
        List<Language> languages = JsonStringLocalizer.Instance.GetAvailableLanguages();
        cbLanguages.DisplayMember = "Name";
        cbLanguages.ValueMember = "Value";
        cbLanguages.DataSource = languages;

        cbLanguages.SelectedValue = Settings.Instance.Language;

        cbLanguages.SelectedIndexChanged += cbLanguages_SelectedValueChanged;
    }

    private void SettingsForm_Load(object sender, EventArgs e)
    {
        //Data Grid not showing at first time ugly fix; done before the form is visible to avoid flicker
        this.settingsTabControl.SelectedIndex = 1;
        this.settingsTabControl.SelectedIndex = 0;
    }

    private void btnAdd_Click(object sender, EventArgs e)
    {
        WindowHandlerForm form = new Forms.WindowHandlerForm(desktop, meetingHotkeys, EditorMode.New);
        DialogResult result = form.ShowDialog();
        if (result == DialogResult.OK)
        {
            if (ruleList.Contains(form.item.Name))
            {
                InformationalDialog.Create(localizer.GetString("dialogs.ruleExists.title", "Rule exists"), localizer.GetString("dialogs.ruleExists.message", "A rule with this name already exists!"), localizer.GetString("dialogs.ruleExists.okText", "OK"), this);
            }
            else
            {
                ruleList.Add(form.item);
                RefreshAndSave();
            }
        }
    }

    private void btnEdit_Click(object sender, EventArgs e)
    {
        if (dgVHandlers.CurrentRow?.DataBoundItem is Rule rule)
        {
            WindowHandlerForm form = new Forms.WindowHandlerForm(desktop, meetingHotkeys, Classes.EditorMode.Edit, rule);
            DialogResult result = form.ShowDialog();
            if (result == DialogResult.OK)
            {
                ruleList.Update(form.item);
                RefreshAndSave();
            }
        }
        else
            return;
    }

    private void btnRemove_Click(object sender, EventArgs e)
    {
        if (dgVHandlers.CurrentRow == null)
            return;

        QuestionDialog.Create(localizer.GetString("dialogs.ruleDelete.title", "Rule deletion"), localizer.GetString("dialogs.ruleDelete.message", "Are you sure you want to delete this rule?"),
            localizer.GetString("dialogs.ruleDelete.yesText", "Delete"),
            localizer.GetString("dialogs.ruleDelete.noText", "Cancel"),
            () =>
            {
                if (dgVHandlers.CurrentRow?.DataBoundItem is Rule rule)
                {
                    ruleList.Remove(rule);
                    RefreshAndSave();
                }
            },
            () => { },
            this
        );
    }

    private void RefreshAndSave()
    {
        dgVHandlers.Invalidate();
        ruleList.Save();
    }

    private void btnSetPosition_Click(object sender, EventArgs e)
    {
        scheduler.ApplyAllNow();
    }

    private void SettingsForm_FormClosing(object sender, FormClosingEventArgs e)
    {
        hotkeyRecorders.Stop();

        if (e.CloseReason == CloseReason.UserClosing)
        {
            if (Settings.Instance.GetSettingsChanged())
            {
                QuestionDialog.Create("WindowMover", localizer.GetString("dialogs.settingsChanged.message", "The settings has been changed, do you want to save them?"),
                    localizer.GetString("dialogs.settingsChanged.yesText", "Yes"),
                    localizer.GetString("dialogs.settingsChanged.noText", "No"),
                    () => { },
                    () =>
                    {
                        Settings.Instance.Load();
                    },
                    this
                );
            }

            Settings.Instance.WindowSettingsLocation = this.Location;

            if (this.WindowState == FormWindowState.Normal)
            {
                Settings.Instance.WindowSettingsSize = this.Size;
            }
            else
            {
                Settings.Instance.WindowSettingsSize = this.RestoreBounds.Size;
            }

            Settings.Instance.Save();

            if (Settings.Instance.Language != JsonStringLocalizer.Instance.GetCurrentLanguage())
                Program.Restart();
        }
    }

    private void btnSaveSettings_Click(object sender, EventArgs e)
    {
        Settings.Instance.Save();
        Settings.Instance.SetSettingsChanged(false);
        meetingHotkeys.Register(Settings.Instance);
    }


    private void dgVHandlers_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
    {
        // Checkbox cells otherwise only commit when the cell loses focus.
        if (dgVHandlers.IsCurrentCellDirty && dgVHandlers.CurrentCell is DataGridViewCheckBoxCell)
            dgVHandlers.CommitEdit(DataGridViewDataErrorContexts.Commit);
    }

    private void dgVHandlers_CellValueChanged(object sender, DataGridViewCellEventArgs e)
    {
        ruleList.Save();
    }

    private void UpdateIntervalEnabled()
    {
        nudSetPositions.Enabled = chkPeriodicPositioning.Checked;
        lblSetPositionsMs.Enabled = chkPeriodicPositioning.Checked;
    }

    // Dragging a row reorders the rules; when several match a window, later rules win. While dragging,
    // the row itself moves through the list, faded, so it shows where it will land.
    private Rectangle dragStartArea = Rectangle.Empty;
    private int dragStartIndex = -1;
    private int dragIndex = -1;
    private Rule? draggedRule;

    private void dgVHandlers_MouseDown(object? sender, MouseEventArgs e)
    {
        DataGridView.HitTestInfo hit = dgVHandlers.HitTest(e.X, e.Y);
        if (e.Button != MouseButtons.Left || hit.RowIndex < 0)
        {
            dragStartArea = Rectangle.Empty;
            return;
        }

        dragStartIndex = hit.RowIndex;
        Size dragSize = SystemInformation.DragSize;
        dragStartArea = new Rectangle(new Point(e.X - dragSize.Width / 2, e.Y - dragSize.Height / 2), dragSize);
    }

    private void dgVHandlers_MouseMove(object? sender, MouseEventArgs e)
    {
        if (!e.Button.HasFlag(MouseButtons.Left) || dragStartArea == Rectangle.Empty || dragStartArea.Contains(e.X, e.Y))
            return;

        dragStartArea = Rectangle.Empty;
        dgVHandlers.EndEdit();
        draggedRule = ruleList.Rules[dragStartIndex];
        dragIndex = dragStartIndex;
        dgVHandlers.Invalidate();

        DragDropEffects result = dgVHandlers.DoDragDrop(draggedRule.Name, DragDropEffects.Move);

        if (result == DragDropEffects.Move)
            ruleList.Save();
        else
            MoveDraggedRow(dragStartIndex);
        dgVHandlers.CurrentCell = dgVHandlers.Rows[dragIndex].Cells[clName.Index];
        draggedRule = null;
        dgVHandlers.Invalidate();
    }

    private void dgVHandlers_DragOver(object? sender, DragEventArgs e)
    {
        // Set only while this list drags one of its rows.
        if (draggedRule == null)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        e.Effect = DragDropEffects.Move;
        Point point = dgVHandlers.PointToClient(new Point(e.X, e.Y));
        int target = dgVHandlers.HitTest(point.X, point.Y).RowIndex;
        // On the column headers, or below the last row.
        if (target < 0)
            target = point.Y < dgVHandlers.ColumnHeadersHeight ? 0 : ruleList.Rules.Count - 1;
        MoveDraggedRow(target);
    }

    private void dgVHandlers_DragLeave(object? sender, EventArgs e)
    {
        // Dropping outside the list cancels: show the row back where it was meanwhile.
        if (draggedRule != null)
            MoveDraggedRow(dragStartIndex);
    }

    private void dgVHandlers_DragDrop(object? sender, DragEventArgs e)
    {
        e.Effect = draggedRule != null ? DragDropEffects.Move : DragDropEffects.None;
    }

    private void MoveDraggedRow(int target)
    {
        if (target == dragIndex)
            return;

        ruleList.Move(dragIndex, target);
        dragIndex = target;
        dgVHandlers.ClearSelection();
    }

    private void dgVHandlers_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (draggedRule == null || e.RowIndex < 0 || dgVHandlers.Rows[e.RowIndex].DataBoundItem != draggedRule || e.CellStyle == null)
            return;

        e.CellStyle.BackColor = e.CellStyle.SelectionBackColor = SystemColors.ControlLight;
        e.CellStyle.ForeColor = e.CellStyle.SelectionForeColor = SystemColors.GrayText;
    }

    private void cbLanguages_SelectedValueChanged(object? sender, EventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.Items.Count > 0 && comboBox.SelectedValue?.ToString() is { } language)
            Settings.Instance.Language = language;
    }
}
