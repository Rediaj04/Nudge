using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Nudge;

/// <summary>Archivo de macro compartible (.nudge o .json).</summary>
internal sealed class MacroFile
{
    public const string FormatName = "nudge-macro";

    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };

    [JsonRequired]
    public string Format { get; set; } = FormatName;
    public int Version { get; set; } = 1;
    public string Name { get; set; } = "Macro";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [JsonRequired]
    public List<MacroEvent> Events { get; set; } = new();

    public static string Serialize(MacroFile macro)
        => JsonSerializer.Serialize(macro, Options);

    public static void Save(string path, MacroFile macro)
        => File.WriteAllText(path, Serialize(macro));

    public static MacroFile Load(string path)
        => Deserialize(File.ReadAllText(path));

    public static MacroFile Deserialize(string json)
    {
        MacroFile? macro;

        try
        {
            macro = JsonSerializer.Deserialize<MacroFile>(json);
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException("The file is not valid JSON.", exception);
        }

        if (macro is null || macro.Format != FormatName || macro.Events is null)
            throw new InvalidDataException("The file is not a Nudge macro.");

        foreach (var item in macro.Events)
        {
            if (!Enum.IsDefined(typeof(MacroEventKind), item.Kind))
                throw new InvalidDataException("The macro contains an unknown action.");

            if (item.Delay < 0)
                item.Delay = 0;
        }

        if (string.IsNullOrWhiteSpace(macro.Name))
            macro.Name = "Macro";

        return macro;
    }
}
