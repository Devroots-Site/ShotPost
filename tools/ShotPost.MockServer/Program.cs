// Test-Server fuer ShotPost: nimmt POSTs auf jedem Pfad an und gibt den Inhalt in der Konsole aus.
//
//   dotnet run --project tools/ShotPost.MockServer [-- Optionen]
//
//   --port <n>                  Port (Standard 5080)
//   --fail                      startet im Fehlermodus (Antwort 500)
//   --verbose                   gibt zusaetzlich das komplette JSON aus
//   --require-header Name=Wert  ohne passenden Header Antwort 401
//
// Tasten zur Laufzeit: F = Fehlermodus an/aus, V = ausfuehrlich an/aus, Q = beenden.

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

// Leere args: die eigenen Optionen sollen nicht als ASP.NET-Konfiguration gelesen werden.
var builder = WebApplication.CreateBuilder([]);
builder.WebHost.UseUrls($"http://localhost:{options.Port}");
builder.Logging.SetMinimumLevel(LogLevel.Warning);

// Ein belegter Port wird unten verstaendlich gemeldet, nicht als Stacktrace des Hosts.
builder.Logging.AddFilter("Microsoft.Extensions.Hosting", LogLevel.None);
var app = builder.Build();

app.MapPost("/{**pfad}", async (HttpRequest request) =>
{
    var nummer = state.NextRequestNumber();
    using var reader = new StreamReader(request.Body);
    var body = await reader.ReadToEndAsync(request.HttpContext.RequestAborted);
    var length = Encoding.UTF8.GetByteCount(body);

    if (options.RequiredHeader is { } required)
    {
        // TryGetValue: ein fehlender Header darf nicht als leerer Wert durchgehen.
        if (
            !request.Headers.TryGetValue(required.Name, out var values)
            || values.ToString() != required.Value
        )
        {
            output.PrintRejected(nummer, request, length, "401 – Header fehlt oder falsch");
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
        output.PrintRejected(nummer, request, length, $"400 – kein gueltiges JSON: {ex.Message}");
        return Results.Json(new { ok = false, fehler = "Kein gueltiges JSON" }, statusCode: 400);
    }

    using (document)
    {
        if (document.RootElement.ValueKind != JsonValueKind.Object)
        {
            output.PrintRejected(nummer, request, length, "400 – JSON-Objekt erwartet");
            return Results.Json(
                new { ok = false, fehler = "JSON-Objekt erwartet" },
                statusCode: 400
            );
        }

        // Modus einmal lesen, damit Konsolenausgabe und Antwort zusammenpassen (F kann jederzeit kommen).
        var fail = state.Fail;
        var verbose = state.Verbose;
        var counts = PayloadCounts.From(document.RootElement);
        output.PrintPayload(nummer, request, length, document.RootElement, counts, fail, verbose);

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
