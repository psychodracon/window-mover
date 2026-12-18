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
    private TimerManager timerManager;
    private HotkeyRecorders hotkeyRecorders = new HotkeyRecorders();
    private MeetingHotkeys meetingHotkeys;

    private JsonStringLocalizer localizer = JsonStringLocalizer.Instance;
    public SettingsForm(Desktop desktop, RuleList ruleList, TimerManager timerManager, MeetingHotkeys meetingHotkeys)
    {
        this.desktop = desktop;
        this.ruleList = ruleList;
        this.timerManager = timerManager;
        this.meetingHotkeys = meetingHotkeys;

        InitializeComponent();

        clActive.Tag = "l10n:columns.active";
        clName.Tag = "l10n:columns.name";
        LocalizeControls();


        this.nudSetPositions.DataBindings.Add(new System.Windows.Forms.Binding("Value", Settings.Instance, "TimerSetPositionTimeout", true, System.Windows.Forms.DataSourceUpdateMode.OnPropertyChanged));
        this.Location = Settings.Instance.WindowSettingsLocation;
        this.Size = Settings.Instance.WindowSettingsSize;

        dgVHandlers.AllowDrop = false;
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
                InformationalDialog.Create(localizer.GetString("dialogs.handleExists.title", "Handle exists"), localizer.GetString("dialogs.handleExists.message", "Handle with given name already exists!"), localizer.GetString("dialogs.handleExists.okText", "OK"), this);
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

        QuestionDialog.Create(localizer.GetString("dialogs.handleDelete.title", "Handle deletion"), localizer.GetString("dialogs.handleDelete.message", "Are you sure you want to delete handle?"),
            localizer.GetString("dialogs.handleDelete.yesText", "Delete"),
            localizer.GetString("dialogs.handleDelete.noText", "Cancel"),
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
        timerManager.RunPassNow();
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

    private void cbLanguages_SelectedValueChanged(object? sender, EventArgs e)
    {
        if (sender is ComboBox comboBox && comboBox.Items.Count > 0 && comboBox.SelectedValue?.ToString() is { } language)
            Settings.Instance.Language = language;
    }
}
