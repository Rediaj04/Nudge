using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;

namespace Nudge;

internal sealed class PointSetting
{
    public int X { get; set; }
    public int Y { get; set; }
}

internal sealed class ClickSettings
{
    public int Hours { get; set; }
    public int Minutes { get; set; }
    public int Seconds { get; set; }
    public int Millis { get; set; } = 100;
    public int ButtonIndex { get; set; }
    public int TypeIndex { get; set; }
    public bool Limit { get; set; }
    public int LimitCount { get; set; } = 100;
    public List<PointSetting> Points { get; set; } = new();
}

internal sealed class ColorSettings
{
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 400;
    public int Height { get; set; } = 300;
    public int Argb { get; set; } = unchecked((int)0xFFFF0000);
    public int Tolerance { get; set; } = 24;
    public int IntervalMs { get; set; } = 250;
    public int ButtonIndex { get; set; }
    public bool StopWhenFound { get; set; }
}

internal sealed class Profile
{
    public string Name { get; set; } = "Perfil";
    public ClickSettings Click { get; set; } = new();
    public List<MacroEvent> Macro { get; set; } = new();
    public ColorSettings Color { get; set; } = new();
}

internal sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public bool Dark { get; set; }
    public int ThemeMode { get; set; } = -1;
    public int HotkeyKey { get; set; } = (int)Keys.F6;
    public int HotkeyModifiers { get; set; }
    public string? LastProfile { get; set; }
    public int WindowWidth { get; set; }
    public int WindowHeight { get; set; }
    public int WindowX { get; set; }
    public int WindowY { get; set; }
    public ClickSettings Click { get; set; } = new();
    public List<MacroEvent> Macro { get; set; } = new();
    public ColorSettings Color { get; set; } = new();

    // Campos heredados de la versión 1.1 (migración).
    public int Hours { get; set; }
    public int Minutes { get; set; }
    public int Seconds { get; set; }
    public int Millis { get; set; }
    public int Button { get; set; }
    public int Type { get; set; }
    public bool Limit { get; set; }
    public int LimitCount { get; set; }
    public List<PointSetting> Points { get; set; } = new();
    public bool Fixed { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
}

internal sealed class ProfileStore
{    public List<Profile> Profiles { get; set; } = new();

    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Nudge",
        "profiles.json");

    public static ProfileStore Load()
    {
        try
        {
            if (!File.Exists(FilePath)) return new ProfileStore();
            return JsonSerializer.Deserialize<ProfileStore>(File.ReadAllText(FilePath)) ?? new ProfileStore();
        }
        catch
        {
            return new ProfileStore();
        }
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // guardar perfiles nunca debe romper la app
        }
    }
}

internal static class AppSettingsStore
{
    public static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Nudge",
        "settings.json");

    public static bool Exists => File.Exists(FilePath);

    public static AppSettings Load()
    {
        try
        {
            if (!Exists) return new AppSettings();
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public static void Save(AppSettings settings)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath,
                JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch
        {
            // guardar ajustes nunca debe romper el cierre
        }
    }
}

/// <summary>Diálogo sencillo para pedir un nombre.</summary>
internal static class Prompt
{
    public static string? Text(IWin32Window owner, string title, string label, string initial)
    {
        using var form = new Form
        {
            Text = title,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            ClientSize = new Size(380, 140),
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            Font = new Font("Segoe UI", 9.75f),
        };

        var caption = new Label { Text = label, Location = new Point(16, 16), AutoSize = true };
        var input = new TextBox { Text = initial, Location = new Point(16, 44), Width = 348 };
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Location = new Point(196, 96), Size = new Size(80, 28) };
        var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(284, 96), Size = new Size(80, 28) };

        form.Controls.AddRange(new Control[] { caption, input, ok, cancel });
        form.AcceptButton = ok;
        form.CancelButton = cancel;

        var result = form.ShowDialog(owner);
        var value = input.Text.Trim();
        return result == DialogResult.OK && value.Length > 0 ? value : null;
    }
}
