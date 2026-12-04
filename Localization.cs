using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace Nudge;

/// <summary>Carga y expone las cadenas de la interfaz en el idioma activo.</summary>
internal static class L
{
    public sealed record Language(string Code, string NativeName);

    public static readonly Language[] Languages =
    {
        new("en", "English"),
        new("es", "Español"),
        new("zh", "中文"),
        new("pt", "Português (BR)"),
        new("fr", "Français"),
        new("de", "Deutsch"),
        new("it", "Italiano"),
        new("ru", "Русский"),
        new("ja", "日本語"),
        new("ko", "한국어"),
        new("ar", "العربية"),
        new("hi", "हिन्दी"),
    };

    private static Dictionary<string, string> _strings = new();
    private static Dictionary<string, string> _fallback = new();

    public static string Current { get; private set; } = "en";

    public static void SetLanguage(string code)
    {
        if (!IsSupported(code))
            code = "en";

        Current = code;
        _fallback = Load("en");
        _strings = code == "en" ? _fallback : Load(code);
    }

    public static bool IsSupported(string? code)
        => code is not null && Array.Exists(Languages, l => l.Code == code);

    public static string DetectFromSystem()
    {
        var code = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.ToLowerInvariant();
        return IsSupported(code) ? code : "en";
    }

    public static string T(string key, params object[] args)
    {
        var text = Lookup(_strings, key) ?? Lookup(_fallback, key) ?? key;
        return args.Length > 0 ? string.Format(text, args) : text;
    }

    private static string? Lookup(Dictionary<string, string> source, string key)
        => source.TryGetValue(key, out var value) && !string.IsNullOrEmpty(value) ? value : null;

    private static Dictionary<string, string> Load(string code)
    {
        try
        {
            var assembly = Assembly.GetExecutingAssembly();
            using var stream = assembly.GetManifestResourceStream($"Nudge.Localization.{code}.json");
            if (stream is null) return new Dictionary<string, string>();

            return JsonSerializer.Deserialize<Dictionary<string, string>>(stream)
                   ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }
}
