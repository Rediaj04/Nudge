using System.Diagnostics;
using System.Threading;
using System.Windows.Forms;

namespace Nudge;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using (var mutex = new Mutex(true, @"Local\Nudge.SingleInstance", out bool createdNew))
        {
            if (!createdNew)
            {
                // Ya hay un Nudge abierto: pedirle que muestre la ventana y salir.
                for (int i = 0; i < 6; i++)
                {
                    Native.BroadcastShowExisting();
                    Thread.Sleep(150);
                }

                return;
            }

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => Log.Write("UI", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            {
                if (e.ExceptionObject is Exception exception)
                    Log.Write("AppDomain", exception);
            };

            Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                Application.Run(new MainForm());
            }
            catch (Exception exception)
            {
                Log.Write("Main", exception);
            }
        }

        // El mutex ya se liberó: seguro reiniciar tras un restablecimiento.
        if (MainForm.RestartRequested)
        {
            try
            {
                Process.Start(new ProcessStartInfo(Application.ExecutablePath) { UseShellExecute = true });
            }
            catch (Exception exception)
            {
                Log.Write("Restart", exception);
            }
        }
    }
}
