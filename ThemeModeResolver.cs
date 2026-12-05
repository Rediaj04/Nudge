namespace Nudge;

/// <summary>Resuelve el modo de tema guardado, incluida la migración desde versiones sin selector.</summary>
internal static class ThemeModeResolver
{
    public const int Light = 0;
    public const int Dark = 1;
    public const int Auto = 2;

    public static int Resolve(int savedMode, bool settingsExist, bool savedDark)
    {
        if (savedMode is >= Light and <= Auto)
            return savedMode;

        // Versiones anteriores solo guardaban el booleano Dark.
        return settingsExist
            ? (savedDark ? Dark : Light)
            : Auto;
    }

    public static bool IsDark(int mode, Func<bool> systemPrefersDark)
        => mode == Dark || (mode == Auto && systemPrefersDark());
}
