using System.Threading;
using System.Windows.Forms;

namespace Nudge;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\Nudge.SingleInstance", out bool createdNew);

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

        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new MainForm());
    }
}
