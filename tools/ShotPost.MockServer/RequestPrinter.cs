using System.Globalization;
using System.Text.Json;

namespace ShotPost.MockServer;

/// <summary>Number of rows per table in the received payload.</summary>
public sealed record PayloadCounts(int Scheiben, int Serien, int Treffer)
{
    public static PayloadCounts From(JsonElement root) =>
        new(Count(root, "Scheiben"), Count(root, "Serien"), Count(root, "Treffer"));

    private static int Count(JsonElement root, string name) =>
        root.ValueKind == JsonValueKind.Object
        && root.TryGetProperty(name, out var array)
        && array.ValueKind == JsonValueKind.Array
            ? array.GetArrayLength()
            : 0;
}

/// <summary>Prints requests to the console in a readable, colored form.</summary>
public sealed class RequestPrinter(ServerOptions options)
{
    /// <summary>These headers are meaningless for testing and are not shown.</summary>
    private static readonly HashSet<string> IgnoredHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Host",
        "Content-Length",
        "Content-Type",
        "Connection",
        "Accept-Encoding",
        "Transfer-Encoding",
        "traceparent",
    };

    // Print umlauts readably instead of as \u escapes (console output only).
    private static readonly JsonSerializerOptions IndentedJson = new()
    {
        WriteIndented = true,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    // Requests arrive in parallel: outputs must not interleave.
    private readonly Lock _consoleLock = new();

    public void PrintStartup(ServerState state)
    {
        lock (_consoleLock)
        {
            Write(ConsoleColor.Cyan, "ShotPost Test-Server laeuft\n");
            Console.WriteLine();
            Console.Write("  In ShotPost unter Einstellungen > Server eintragen: ");
            Write(ConsoleColor.White, $"http://localhost:{options.Port}/sync\n");
            if (options.RequiredHeader is { } h)
                Console.WriteLine($"  Erwarteter Header: {h.Name} = {h.Value}");
            Console.WriteLine(
                "  Tasten: F = Fehlermodus an/aus, V = ausfuehrlich an/aus, Q = beenden"
            );
            Console.WriteLine();
            WriteMode(state);
        }
    }

    public void PrintModeChange(ServerState state)
    {
        lock (_consoleLock)
            WriteMode(state);
    }

    public void PrintRejected(int number, HttpRequest request, int length, string reason)
    {
        lock (_consoleLock)
        {
            WriteRequestHeader(number, request, length);
            Write(ConsoleColor.Red, $"  -> {reason}\n\n");
        }
    }

    public void PrintPayload(
        int number,
        HttpRequest request,
        int length,
        JsonElement root,
        PayloadCounts counts,
        bool fail,
        bool verbose
    )
    {
        lock (_consoleLock)
        {
            WriteRequestHeader(number, request, length);
            Console.WriteLine(
                $"  {counts.Scheiben} Scheiben · {counts.Serien} Serien · {counts.Treffer} Treffer"
            );

            if (
                root.TryGetProperty("Scheiben", out var scheiben)
                && scheiben.ValueKind == JsonValueKind.Array
            )
            {
                foreach (var scheibe in scheiben.EnumerateArray())
                    Console.WriteLine("    " + DescribeScheibe(scheibe));
            }

            if (verbose)
            {
                Write(ConsoleColor.DarkGray, JsonSerializer.Serialize(root, IndentedJson) + "\n");
            }

            if (fail)
                Write(ConsoleColor.Red, "  -> 500 (Fehlermodus)\n\n");
            else
                Write(ConsoleColor.Green, "  -> 200 OK\n\n");
        }
    }

    /// <summary>
    /// One line per Scheibe. The field selection in ShotPost is configurable, so only show fields
    /// that are actually in the payload.
    /// </summary>
    private static string DescribeScheibe(JsonElement scheibe)
    {
        var parts = new List<string> { $"#{Field(scheibe, "ScheibenID") ?? "?"}" };

        var name = string.Join(
            " ",
            new[] { Field(scheibe, "Vorname"), Field(scheibe, "Nachname") }.Where(s =>
                s is not null
            )
        );
        if (name.Length > 0)
            parts.Add(name);

        AddIfPresent(parts, scheibe, "Disziplin", "");
        AddIfPresent(parts, scheibe, "TotalRing", "Ringe ");
        AddIfPresent(parts, scheibe, "Zeitstempel", "");
        return string.Join(" · ", parts);
    }

    private static void AddIfPresent(
        List<string> parts,
        JsonElement element,
        string field,
        string prefix
    )
    {
        if (Field(element, field) is { } value)
            parts.Add(prefix + value);
    }

    private static string? Field(JsonElement element, string name)
    {
        // Elements of "Scheiben" need not be objects (e.g. [1,2]).
        if (
            element.ValueKind != JsonValueKind.Object
            || !element.TryGetProperty(name, out var value)
        )
            return null;

        return value.ValueKind switch
        {
            JsonValueKind.Null or JsonValueKind.Undefined => null,
            JsonValueKind.String => value.GetString(),
            _ => value.GetRawText(),
        };
    }

    private void WriteRequestHeader(int number, HttpRequest request, int length)
    {
        var time = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        Write(ConsoleColor.Yellow, $"[{time}] #{number} POST {request.Path} ({length} Bytes)\n");

        foreach (var header in request.Headers)
        {
            if (IgnoredHeaders.Contains(header.Key))
                continue;
            Write(
                ConsoleColor.DarkGray,
                $"  {header.Key}: {Mask(header.Key, header.Value.ToString())}\n"
            );
        }
    }

    /// <summary>Show secrets (Authorization, keys, tokens, expected header) only partially.</summary>
    private string Mask(string name, string value)
    {
        var secret =
            name.Contains("auth", StringComparison.OrdinalIgnoreCase)
            || name.Contains("key", StringComparison.OrdinalIgnoreCase)
            || name.Contains("token", StringComparison.OrdinalIgnoreCase)
            || string.Equals(
                name,
                options.RequiredHeader?.Name,
                StringComparison.OrdinalIgnoreCase
            );
        if (!secret || value.Length <= 4)
            return value;
        return value[..4] + new string('*', Math.Min(8, value.Length - 4));
    }

    private static void WriteMode(ServerState state)
    {
        Console.Write("  Modus: ");
        if (state.Fail)
            Write(ConsoleColor.Red, "Fehler (500)");
        else
            Write(ConsoleColor.Green, "OK (200)");
        Console.WriteLine(state.Verbose ? " · ausfuehrlich" : " · kompakt");
        Console.WriteLine();
    }

    private static void Write(ConsoleColor color, string text)
    {
        var previous = Console.ForegroundColor;
        Console.ForegroundColor = color;
        Console.Write(text);
        Console.ForegroundColor = previous;
    }
}
