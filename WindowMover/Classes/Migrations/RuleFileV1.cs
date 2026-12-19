using System.Text.Json;
using WindowMover.Classes.Managers;

namespace WindowMover.Classes.Migrations;

/// <summary>
/// Upgrades <c>data.dat</c> from format v1 (WindowMover 1.0.2 and older: a JSON array of flat
/// rules) to the current <see cref="RuleFile"/> format. The v1 file is kept as <c>data.v1.bak</c>.
/// </summary>
/// <remarks>
/// Everything about v1 lives in this file, so it can be deleted once no v1 files are left. Remove
/// it together with the <see cref="UpgradeFile"/> call in <see cref="RuleList"/>.
/// </remarks>
public static class RuleFileV1
{
    public const string BackupFileName = "data.v1.bak";

    /// <summary>Rewrites the file at <paramref name="path"/> in the current format if it is a v1 file.</summary>
    public static void UpgradeFile(string path)
    {
        if (!File.Exists(path))
            return;

        byte[] data = File.ReadAllBytes(path);
        if (!IsV1(data))
            return;

        string backupPath = Path.Combine(Path.GetDirectoryName(path) ?? "", BackupFileName);
        if (!File.Exists(backupPath))
            File.Copy(path, backupPath);

        File.WriteAllBytes(path, RuleFile.Serialize(Migrate(data)));
    }

    /// <summary>A v1 file is a JSON array; every later format is a JSON object.</summary>
    public static bool IsV1(byte[] data)
    {
        Utf8JsonReader reader = new Utf8JsonReader(data, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip });
        return reader.Read() && reader.TokenType == JsonTokenType.StartArray;
    }

    public static List<Rule> Migrate(byte[] data)
    {
        List<RuleV1> oldRules = JsonSerializer.Deserialize<List<RuleV1>>(data) ?? new List<RuleV1>();
        return oldRules.Select(Migrate).ToList();
    }

    private static Rule Migrate(RuleV1 old)
    {
        return new Rule
        {
            Id = old.guid == Guid.Empty ? Guid.NewGuid() : old.guid,
            Name = old.handlerName ?? "",
            Active = old.handlerActive,
            Window = new Criteria
            {
                Title = old.windowTitle ?? "",
                TitleMode = old.windowTitleModifier,
                Class = old.windowClass ?? "",
                UseClass = old.useWindowClass,
                ProcessPath = old.processName ?? "",
                UseProcessPath = old.useProcessName,
            },
            UseParent = old.useParent,
            Parent = new Criteria
            {
                Title = old.parentWindowTitle ?? "",
                TitleMode = old.parentWindowTitleModifier,
                Class = old.parentWindowClass ?? "",
                UseClass = old.useParentWindowClass,
                ProcessPath = old.parentProcessName ?? "",
                UseProcessPath = old.useParentProcessName,
            },
            Placement = new Placement
            {
                ChangePosition = old.changePosition,
                X = old.positionX,
                Y = old.positionY,
                ChangeSize = old.changeSize,
                Width = old.sizeX,
                Height = old.sizeY,
                AlwaysOnTop = old.alwaysOnTop,
                Borderless = old.borderless,
            },
            Hotkeys = new MeetingToggles
            {
                Mute = new MeetingToggle { Enabled = old.toggleMute, Keys = old.toggleMuteHotkey, Global = old.toggleMuteIsGlobal },
                Sound = new MeetingToggle { Enabled = old.toggleSound, Keys = old.toggleSoundHotkey, Global = old.toggleSoundIsGlobal },
                Camera = new MeetingToggle { Enabled = old.toggleCamera, Keys = old.toggleCameraHotkey, Global = old.toggleCameraIsGlobal },
            },
        };
    }

    /// <summary>
    /// A v1 rule, exactly as 1.0.2's <c>WindowHandler</c> was serialized. The property names are the
    /// file format: do not rename them. Fields 1.0.2 saved but never used are left out and ignored.
    /// </summary>
    private sealed class RuleV1
    {
        public string? handlerName { get; set; }
        public bool handlerActive { get; set; }

        public string? windowTitle { get; set; }
        public WindowCompareTemplate windowTitleModifier { get; set; }
        public string? windowClass { get; set; }
        public bool useWindowClass { get; set; }
        public string? processName { get; set; }
        public bool useProcessName { get; set; }

        public bool useParent { get; set; }
        public string? parentWindowTitle { get; set; }
        public WindowCompareTemplate parentWindowTitleModifier { get; set; }
        public string? parentWindowClass { get; set; }
        public bool useParentWindowClass { get; set; }
        public string? parentProcessName { get; set; }
        public bool useParentProcessName { get; set; }

        public bool changePosition { get; set; }
        public int positionX { get; set; }
        public int positionY { get; set; }
        public bool changeSize { get; set; }
        public int sizeX { get; set; }
        public int sizeY { get; set; }
        public bool alwaysOnTop { get; set; }
        public bool borderless { get; set; }

        public bool toggleMute { get; set; }
        public bool toggleSound { get; set; }
        public bool toggleCamera { get; set; }
        public bool toggleMuteIsGlobal { get; set; }
        public bool toggleSoundIsGlobal { get; set; }
        public bool toggleCameraIsGlobal { get; set; }
        public Keys toggleMuteHotkey { get; set; }
        public Keys toggleSoundHotkey { get; set; }
        public Keys toggleCameraHotkey { get; set; }

        public Guid guid { get; set; }
    }
}
