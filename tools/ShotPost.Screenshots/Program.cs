// Screenshots for the user manual (user-docs/): starts the real ShotPost windows headless,
// fills them with test data from a Docker test database and saves one PNG per page/state.
//
//   docker compose up -d
//   dotnet run --project tools/ShotPost.Screenshots [-- <output folder>]
//
// Default output: user-docs/public/screenshots. Details: docs/getStarted/screenshots.md

using System;
using System.IO;
using System.Threading;
using Avalonia;
using Avalonia.Headless;
using Avalonia.Threading;
using ShotPost;
using ShotPost.Screenshots;

var output = Path.GetFullPath(
    args.Length > 0 ? args[0] : Path.Combine(RepoRoot.Find(), "user-docs", "public", "screenshots")
);

AppBuilder
    .Configure<App>()
    .UseSkia()
    .UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false })
    .WithInterFont()
    .SetupWithoutStarting();

var exitCode = 0;
using var done = new CancellationTokenSource();
Dispatcher.UIThread.Post(async () =>
{
    try
    {
        await new ScreenshotRun(output).RunAsync();
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Screenshots fehlgeschlagen: {ex}");
        exitCode = 1;
    }
    finally
    {
        done.Cancel();
    }
});
Dispatcher.UIThread.MainLoop(done.Token);
return exitCode;
