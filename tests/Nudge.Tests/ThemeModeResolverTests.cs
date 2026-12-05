namespace Nudge.Tests;

public class ThemeModeResolverTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    public void KeepsValidSavedMode(int saved, int expected)
    {
        Assert.Equal(expected, ThemeModeResolver.Resolve(saved, settingsExist: true, savedDark: true));
    }

    [Fact]
    public void MigratesOldDarkPreference()
    {
        Assert.Equal(ThemeModeResolver.Dark, ThemeModeResolver.Resolve(-1, settingsExist: true, savedDark: true));
    }

    [Fact]
    public void MigratesOldLightPreference()
    {
        Assert.Equal(ThemeModeResolver.Light, ThemeModeResolver.Resolve(-1, settingsExist: true, savedDark: false));
    }

    [Fact]
    public void FreshInstallStartsInAutomaticMode()
    {
        Assert.Equal(ThemeModeResolver.Auto, ThemeModeResolver.Resolve(-1, settingsExist: false, savedDark: false));
    }

    [Fact]
    public void InvalidModeFallsBackToDarkForExistingSettings()
    {
        Assert.Equal(ThemeModeResolver.Dark, ThemeModeResolver.Resolve(99, settingsExist: true, savedDark: true));
    }

    [Fact]
    public void ManualModesIgnoreTheSystemPreference()
    {
        Assert.True(ThemeModeResolver.IsDark(ThemeModeResolver.Dark, () => false));
        Assert.False(ThemeModeResolver.IsDark(ThemeModeResolver.Light, () => true));
    }

    [Fact]
    public void AutomaticModeFollowsTheSystem()
    {
        Assert.True(ThemeModeResolver.IsDark(ThemeModeResolver.Auto, () => true));
        Assert.False(ThemeModeResolver.IsDark(ThemeModeResolver.Auto, () => false));
    }
}
