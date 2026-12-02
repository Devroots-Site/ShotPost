using System;
using System.Threading.Tasks;
using Avalonia;
using ShotPost.Services;

namespace ShotPost;

internal sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        // Crashes end up in the log file so users can report them (see AppLog).
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLog.Error(
                "Unerwarteter Fehler, ShotPost wird beendet.",
                e.ExceptionObject as Exception
            );
        TaskScheduler.UnobservedTaskException += (_, e) =>
            AppLog.Error("Unbehandelter Fehler in einer Hintergrundaufgabe.", e.Exception);

        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder
            .Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
