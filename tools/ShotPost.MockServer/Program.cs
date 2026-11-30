// Test server for ShotPost: accepts POSTs on any path and prints the content to the console.
//
//   dotnet run --project tools/ShotPost.MockServer [-- options]
//
//   --port <n>                   port (default 5080)
//   --fail                       starts in failure mode (response 500)
//   --verbose                    additionally prints the complete JSON
//   --require-header Name=Value  response 401 without a matching header
//
// Keys at runtime: F = failure mode on/off, V = verbose on/off, Q = quit.

using System.Text;
using System.Text.Json;
using ShotPost.MockServer;

var options = ServerOptions.Parse(args);
if (options is null)
{
    Console.Error.WriteLine(ServerOptions.Usage);
    return 1;
}

var state = new ServerState { Fail = options.Fail, Verbose = options.Verbose };
var output = new RequestPrinter(options);

// Empty args: our own options must not be read as ASP.NET configuration.
var builder = WebApplication.CreateBuilder([]);
builder.WebHost.UseUrls($"http://localhost:{options.Port}");
builder.Logging.SetMinimumLevel(LogLevel.Warning);

// A port already in use is reported clearly below, not as a stack trace from the host.
builder.Logging.AddFilter("Microsoft.Extensions.Hosting", LogLevel.None);
var app = builder.Build();

app.MapPost("/{**pfad}", async (HttpRequest request) =>
{
    var number = state.NextRequestNumber();
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
    var length = Encoding.UTF8.GetByteCount(body);

    if (options.RequiredHeader is { } required)
    {
        // TryGetValue: a missing header must not pass as an empty value.
        if (
            !request.Headers.TryGetValue(required.Name, out var values)
            || values.ToString() != required.Value
        )
        {
            output.PrintRejected(number, request, length, "401 – Header fehlt oder falsch");
            return Results.Json(
                new { ok = false, fehler = "Header fehlt oder falsch" },
                statusCode: 401
            );
        }
    }

    JsonDocument document;
    try
    {
        document = JsonDocument.Parse(body);
    }
    catch (JsonException ex)
    {
        output.PrintRejected(number, request, length, $"400 – kein gueltiges JSON: {ex.Message}");
        return Results.Json(new { ok = false, fehler = "Kein gueltiges JSON" }, statusCode: 400);
    }

    using (document)
    {
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            output.PrintRejected(number, request, length, "400 – JSON-Objekt erwartet");
            return Results.Json(
                new { ok = false, fehler = "JSON-Objekt erwartet" },
                statusCode: 400
            );
        }

        // Read the mode once so console output and response match (F can come at any time).
        var fail = state.Fail;
        var verbose = state.Verbose;
        var counts = PayloadCounts.From(document.RootElement);
        output.PrintPayload(number, request, length, document.RootElement, counts, fail, verbose);

        return fail
            ? Results.Json(
                new { ok = false, fehler = "Simulierter Fehler (Fehlermodus)" },
                statusCode: 500
            )
            : Results.Json(
                new
                {
                    ok = true,
                    empfangen = new
                    {
                        scheiben = counts.Scheiben,
                        serien = counts.Serien,
                        treffer = counts.Treffer,
                    },
                }
            );
    }
});

try
{
    await app.StartAsync();
}
catch (IOException ex)
{
    Console.Error.WriteLine(
        $"Port {options.Port} ist belegt ({ex.Message}). Anderen Port mit --port <n> waehlen."
    );
    return 1;
}
output.PrintStartup(state);

// Only poll the keyboard when a real console is attached (not with redirected input).
if (!Console.IsInputRedirected)
{
    _ = Task.Run(async () =>
    {
        while (true)
        {
            var key = Console.ReadKey(intercept: true).Key;
            switch (key)
            {
                case ConsoleKey.F:
                    state.Fail = !state.Fail;
                    output.PrintModeChange(state);
                    break;
                case ConsoleKey.V:
                    state.Verbose = !state.Verbose;
                    output.PrintModeChange(state);
                    break;
                case ConsoleKey.Q:
                    await app.StopAsync();
                    return;
            }
        }
    });
}

await app.WaitForShutdownAsync();
return 0;
