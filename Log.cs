using System.IO;
using System.Text;
using System.Windows.Forms;

namespace Nudge;

/// <summary>Registro local de errores en %APPDATA%\Nudge\logs.</summary>
internal static class Log
{
    public static string FolderPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "Nudge",
        "logs");

    public static void Write(string context, Exception exception)
    {
        try
        {
            Directory.CreateDirectory(FolderPath);

            string file = Path.Combine(FolderPath, $"error-{DateTime.Now:yyyyMMdd}.log");
            var text = new StringBuilder()
                .AppendLine(new string('-', 60))
                .AppendLine($"Nudge {Application.ProductVersion}")
                .AppendLine($"When: {DateTime.Now:yyyy-MM-dd HH:mm:ss}")
                .AppendLine($"Context: {context}")
                .AppendLine(exception.ToString())
                .ToString();

            File.AppendAllText(file, text, Encoding.UTF8);
        }
        catch
        {
            // el registro nunca debe romper la app
        }
    }
}
