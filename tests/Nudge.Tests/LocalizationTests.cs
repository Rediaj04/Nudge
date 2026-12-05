using System.Text.Json;
using System.Text.RegularExpressions;

namespace Nudge.Tests;

public class LocalizationTests
{
    private static readonly string[] ExpectedLanguages =
        { "ar", "de", "en", "es", "fr", "hi", "it", "ja", "ko", "pt", "ru", "zh" };

    private static string Folder => Path.Combine(AppContext.BaseDirectory, "Localization");

    private static Dictionary<string, string> Read(string code)
    {
        string path = Path.Combine(Folder, code + ".json");
        using var document = JsonDocument.Parse(File.ReadAllText(path));

        return document.RootElement
            .EnumerateObject()
            .ToDictionary(property => property.Name, property => property.Value.GetString() ?? "");
    }

    private static HashSet<string> Placeholders(string value)
        => Regex.Matches(value, @"\{\d+\}")
            .Select(match => match.Value)
            .ToHashSet();

    [Fact]
    public void AllExpectedLanguageFilesExist()
    {
        foreach (string code in ExpectedLanguages)
            Assert.True(File.Exists(Path.Combine(Folder, code + ".json")), $"Falta {code}.json");
    }

    [Fact]
    public void AllLanguagesHaveTheSameKeysAsEnglish()
    {
        var english = Read("en").Keys.OrderBy(key => key).ToArray();

        foreach (string code in ExpectedLanguages)
        {
            var keys = Read(code).Keys.OrderBy(key => key).ToArray();
            Assert.True(english.SequenceEqual(keys),
                $"{code}.json tiene claves distintas: faltan [{string.Join(", ", english.Except(keys))}] sobran [{string.Join(", ", keys.Except(english))}]");
        }
    }

    [Fact]
    public void NoTranslationIsEmpty()
    {
        foreach (string code in ExpectedLanguages)
        {
            foreach (var (key, value) in Read(code))
                Assert.False(string.IsNullOrWhiteSpace(value), $"{code}.json: '{key}' está vacío");
        }
    }

    [Fact]
    public void FormatPlaceholdersArePreserved()
    {
        var english = Read("en");

        foreach (string code in ExpectedLanguages)
        {
            var translation = Read(code);

            foreach (var (key, value) in english)
            {
                var expected = Placeholders(value);
                if (expected.Count == 0) continue;

                Assert.True(expected.SetEquals(Placeholders(translation[key])),
                    $"{code}.json: '{key}' no conserva los marcadores de formato");
            }
        }
    }

    [Fact]
    public void ContainsFeatureKeysUsedByTheApp()
    {
        var english = Read("en");

        foreach (string key in new[] { "tray.dataFolder", "tray.reset", "reset.confirm", "theme.light", "theme.auto" })
            Assert.True(english.ContainsKey(key), $"Falta la clave '{key}'");
    }

    [Fact]
    public void NoLanguageHasDuplicateKeys()
    {
        foreach (string code in ExpectedLanguages)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(Path.Combine(Folder, code + ".json")));
            var names = document.RootElement.EnumerateObject().Select(property => property.Name).ToArray();

            Assert.Equal(names.Length, names.Distinct().Count());
        }
    }
}
