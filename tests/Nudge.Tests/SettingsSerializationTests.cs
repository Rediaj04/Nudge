using System.Text.Json;
using System.Windows.Forms;

namespace Nudge.Tests;

public class SettingsSerializationTests
{
    [Fact]
    public void DefaultsAreStable()
    {
        var settings = new AppSettings();

        Assert.Equal("en", settings.Language);
        Assert.Equal(-1, settings.ThemeMode);
        Assert.Equal((int)Keys.F6, settings.HotkeyKey);
        Assert.Equal(100, settings.Click.Millis);
        Assert.Equal(24, settings.Color.Tolerance);
        Assert.Empty(settings.Macro);
    }

    [Fact]
    public void RoundTripKeepsWindowMacroAndColorData()
    {
        var settings = new AppSettings
        {
            Language = "es",
            ThemeMode = ThemeModeResolver.Auto,
            Dark = true,
            HotkeyKey = (int)Keys.F8,
            WindowX = 120,
            WindowY = 90,
            WindowWidth = 1100,
            WindowHeight = 766,
        };

        settings.Click.Millis = 250;
        settings.Click.Limit = true;
        settings.Click.LimitCount = 50;
        settings.Click.Points.Add(new PointSetting { X = 10, Y = 20 });
        settings.Click.Points.Add(new PointSetting { X = 30, Y = 40 });

        settings.Macro.Add(new MacroEvent { Delay = 150, Kind = MacroEventKind.Move, X = 1, Y = 2 });
        settings.Macro.Add(new MacroEvent { Delay = 0, Kind = MacroEventKind.KeyDown, Data = (int)Keys.A });

        settings.Color.Tolerance = 12;
        settings.Color.StopWhenFound = true;

        string json = JsonSerializer.Serialize(settings);
        var copy = JsonSerializer.Deserialize<AppSettings>(json)!;

        Assert.Equal("es", copy.Language);
        Assert.Equal(ThemeModeResolver.Auto, copy.ThemeMode);
        Assert.Equal(120, copy.WindowX);
        Assert.Equal(1100, copy.WindowWidth);
        Assert.Equal(250, copy.Click.Millis);
        Assert.Equal(2, copy.Click.Points.Count);
        Assert.Equal(new PointSetting { X = 30, Y = 40 }.X, copy.Click.Points[1].X);
        Assert.Equal(2, copy.Macro.Count);
        Assert.Equal(MacroEventKind.KeyDown, copy.Macro[1].Kind);
        Assert.Equal(12, copy.Color.Tolerance);
        Assert.True(copy.Color.StopWhenFound);
    }

    [Fact]
    public void MissingThemeModeStaysUnsetForMigration()
    {
        const string json = """
        {
          "Language": "en",
          "Dark": true
        }
        """;

        var settings = JsonSerializer.Deserialize<AppSettings>(json)!;

        Assert.Equal(-1, settings.ThemeMode);
        Assert.True(settings.Dark);
        Assert.Equal(ThemeModeResolver.Dark,
            ThemeModeResolver.Resolve(settings.ThemeMode, settingsExist: true, settings.Dark));
    }
}
