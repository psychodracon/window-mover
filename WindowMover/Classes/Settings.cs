using System.Text.Json.Serialization;

namespace WindowMover.Classes;

/// <summary>
/// App-wide settings, saved in <c>settings.dat</c>. The property names are the file format. Setting a
/// property to a new value marks the settings as changed, so Settings can ask before discarding them.
/// </summary>
[Serializable]
public partial class Settings
{
    private static Settings? _instance;
    public static Settings Instance
    {
        get
        {
            if (_instance == null) { _instance = new Settings(); }
            return _instance;
        }
    }

    private bool settingsChanged;

    public System.Drawing.Point WindowSettingsLocation { get; set => SetField(ref field, value); } = new System.Drawing.Point(0, 0);
    public System.Drawing.Size WindowSettingsSize { get; set => SetField(ref field, value); } = new System.Drawing.Size(500, 500);
    public int TimerFullscreenDetectionTimeout { get; set => SetField(ref field, value); } = 1500;
    public int TimerSetPositionTimeout { get; set => SetField(ref field, value); } = 2500;
    public bool Positioning { get; set => SetField(ref field, value); } = true;
    /// <summary>Also puts windows back on a timer, every <see cref="TimerSetPositionTimeout"/> ms.</summary>
    public bool PeriodicPositioning { get; set => SetField(ref field, value); }
    public Keys ToggleMuteHotkey { get; set => SetField(ref field, value); }
    public Keys ToggleSoundHotkey { get; set => SetField(ref field, value); }
    public Keys ToggleCameraHotkey { get; set => SetField(ref field, value); }
    public bool SupportMSTeams { get; set => SetField(ref field, value); }
    public string Language { get; set => SetField(ref field, value); } = "en-US";

    [JsonConstructorAttribute]
    private Settings()
    {
    }

    private void SetField<T>(ref T field, T value)
    {
        if (!EqualityComparer<T>.Default.Equals(field, value))
        {
            field = value;
            settingsChanged = true;
        }
    }

    public bool Save()
    {
        System.IO.Directory.CreateDirectory(Helpers.GetSettingsPath());
        byte[] arrayToSave = Helpers.ObjectToByteArray(Instance);
        bool done = Helpers.ByteArrayToFile(String.Format("{0}\\settings.dat", Helpers.GetSettingsPath()), arrayToSave);

        return done;
    }

    public bool Load()
    {
        if (System.IO.Directory.Exists(Helpers.GetSettingsPath()))
        {
            byte[]? arrayToSave = Helpers.FileToByteArray(String.Format("{0}\\settings.dat", Helpers.GetSettingsPath()));
            if (arrayToSave != null)
                _instance = Helpers.ByteArrayToObject<Settings>(arrayToSave);
            else
                return false;
        }
        return true;
    }

    public void SetSettingsChanged(bool settingsChanged)
    {
        this.settingsChanged = settingsChanged;
    }

    public bool GetSettingsChanged()
    {
        return this.settingsChanged;
    }
}
