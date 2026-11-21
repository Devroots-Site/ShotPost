// Test-Server fuer ShotPost: nimmt POSTs auf jedem Pfad an und gibt den Inhalt in der Konsole aus.
//
//   dotnet run --project tools/MockServer [-- Optionen]
//
//   --port <n>                  Port (Standard 5080)
//   --fail                      startet im Fehlermodus (Antwort 500)
//   --verbose                   gibt zusaetzlich das komplette JSON aus
//   --require-header Name=Wert  ohne passenden Header Antwort 401
//
// Tasten zur Laufzeit: F = Fehlermodus an/aus, V = ausfuehrlich an/aus, Q = beenden.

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

// Leere args: die eigenen Optionen sollen nicht als ASP.NET-Konfiguration gelesen werden.
var builder = WebApplication.CreateBuilder([]);
builder.WebHost.UseUrls($"http://localhost:{options.Port}");
builder.Logging.SetMinimumLevel(LogLevel.Warning);
var app = builder.Build();

app.MapPost("/{**pfad}", async (HttpRequest request) =>
{
    var nummer = state.NextRequestNumber();
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync(request.HttpContext.RequestAborted);

    if (options.RequiredHeader is { } required)
    {
        var value = request.Headers[required.Name].ToString();
        if (value != required.Value)
        {
            output.PrintRejected(nummer, request, body.Length, "401 – Header fehlt oder falsch");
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
        output.PrintRejected(
            nummer,
            request,
            body.Length,
            $"400 – kein gueltiges JSON: {ex.Message}"
        );
        return Results.Json(new { ok = false, fehler = "Kein gueltiges JSON" }, statusCode: 400);
    }

    using (document)
    {
        var counts = PayloadCounts.From(document.RootElement);
        output.PrintPayload(nummer, request, body.Length, document.RootElement, counts, state);

        return state.Fail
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

await app.StartAsync();
output.PrintStartup(state);

// Tastatur nur abfragen, wenn eine echte Konsole dranhaengt (nicht bei umgeleiteter Eingabe).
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
