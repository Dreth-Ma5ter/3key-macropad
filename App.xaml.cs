using System.IO;
using System.Windows;

namespace TriKeyStudio;

public partial class App : Application
{
    public App()
    {
        DispatcherUnhandledException += (_, e) =>
        {
            LogError("DispatcherUnhandledException", e.Exception);
            e.Handled = true;
            Shutdown(1);
        };
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                LogError("UnhandledException", ex);
        };
    }

    private static void LogError(string kind, Exception ex)
    {
        try
        {
            File.WriteAllText(
                Path.Combine(AppContext.BaseDirectory, "error.log"),
                $"{kind}: {ex}\n");
        }
        catch
        {
        }
    }
}
