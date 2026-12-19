using System.Text;
using WindowMover.Classes;

namespace WindowMover.Tests;

public class SettingsTests
{
    [Fact]
    public void Setting_a_new_value_marks_the_settings_as_changed_and_the_same_value_does_not()
    {
        Settings settings = Settings.Instance;
        int interval = settings.TimerSetPositionTimeout;
        try
        {
            settings.SetSettingsChanged(false);
            settings.TimerSetPositionTimeout = interval;
            Assert.False(settings.GetSettingsChanged());

            settings.TimerSetPositionTimeout = interval + 1;
            Assert.True(settings.GetSettingsChanged());

            settings.SetSettingsChanged(false);
            Assert.False(settings.GetSettingsChanged());
        }
        finally
        {
            settings.TimerSetPositionTimeout = interval;
            settings.SetSettingsChanged(false);
        }
    }

    [Fact]
    public void Settings_saved_before_periodic_positioning_existed_load_with_it_off()
    {
        // settings.dat as WindowMover 1.0.2 saved it.
        const string oldFile = """
            {"WindowSettingsLocation":{"IsEmpty":false,"X":10,"Y":20},"WindowSettingsSize":{"IsEmpty":false,"Width":700,"Height":500},"TimerFullscreenDetectionTimeout":1500,
             "TimerSetPositionTimeout":3000,"Positioning":true,"ToggleMuteHotkey":0,"ToggleSoundHotkey":0,
             "ToggleCameraHotkey":0,"SupportMSTeams":true,"Language":"pl-PL"}
            """;

        Settings loaded = Helpers.ByteArrayToObject<Settings>(Encoding.UTF8.GetBytes(oldFile))!;

        Assert.False(loaded.PeriodicPositioning);
        Assert.True(loaded.Positioning);
        Assert.Equal(3000, loaded.TimerSetPositionTimeout);
        Assert.Equal("pl-PL", loaded.Language);
    }

    [Fact]
    public void Periodic_positioning_survives_a_save_and_load()
    {
        Settings settings = Helpers.ByteArrayToObject<Settings>(Encoding.UTF8.GetBytes("""{"PeriodicPositioning":true}"""))!;

        Settings reloaded = Helpers.ByteArrayToObject<Settings>(Helpers.ObjectToByteArray(settings))!;

        Assert.True(reloaded.PeriodicPositioning);
    }
}
