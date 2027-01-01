using System.Text;

namespace RestaurantManagement.UI2.WinUI;

internal static class StartupDiagnostics
{
    private static readonly object Sync = new();

    public static void Register()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            Write("AppDomain.UnhandledException", args.ExceptionObject as Exception
                ?? new Exception(args.ExceptionObject?.ToString() ?? "Unknown exception"));

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            Write("TaskScheduler.UnobservedTaskException", args.Exception);
        };
    }

    public static void Write(string stage, Exception exception)
        => Write(stage, exception.ToString());

    public static void Write(string stage, string detail)
    {
        try
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SwapDigit",
                "Logs");
            Directory.CreateDirectory(directory);

            var path = Path.Combine(directory, "windows-startup.log");
            var entry = new StringBuilder()
                .AppendLine($"[{DateTimeOffset.Now:O}] {stage}")
                .AppendLine(detail)
                .AppendLine(new string('-', 80))
                .ToString();

            lock (Sync)
            {
                File.AppendAllText(path, entry, Encoding.UTF8);
            }
        }
        catch
        {
            // Diagnostics must never replace or hide the original startup failure.
        }
    }
}
