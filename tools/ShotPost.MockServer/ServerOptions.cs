namespace ShotPost.MockServer;

/// <summary>Ein Header, den jeder Request mitbringen muss (Option --require-header).</summary>
public sealed record RequiredHeader(string Name, string Value);

/// <summary>Kommandozeilen-Optionen des Test-Servers.</summary>
public sealed record ServerOptions(
    int Port,
    bool Fail,
    bool Verbose,
    RequiredHeader? RequiredHeader
)
{
    public const int DefaultPort = 5080;

    public const string Usage = """
        Aufruf: dotnet run --project tools/ShotPost.MockServer -- [Optionen]

          --port <n>                  Port (Standard 5080)
          --fail                      startet im Fehlermodus (Antwort 500)
          --verbose                   gibt zusaetzlich das komplette JSON aus
          --require-header Name=Wert  ohne passenden Header Antwort 401
        """;

    /// <summary>Liest die Optionen; <c>null</c> bei ungueltiger Eingabe.</summary>
    public static ServerOptions? Parse(string[] args)
    {
        var port = DefaultPort;
        var fail = false;
        var verbose = false;
        RequiredHeader? header = null;

        for (var i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--port" when i + 1 < args.Length && int.TryParse(args[i + 1], out var p):
                    port = p;
                    i++;
                    break;
                case "--fail":
                    fail = true;
                    break;
                case "--verbose":
                    verbose = true;
                    break;
                case "--require-header" when i + 1 < args.Length && args[i + 1].Contains('='):
                    var parts = args[i + 1].Split('=', 2);
                    if (parts[0].Trim().Length == 0)
                        return null;
                    header = new RequiredHeader(parts[0].Trim(), parts[1]);
                    i++;
                    break;
                default:
                    return null;
            }
        }

        return port is >= 1 and <= 65535 ? new ServerOptions(port, fail, verbose, header) : null;
    }
}

/// <summary>Zustand, den die Tastatur zur Laufzeit aendert (wird aus mehreren Threads gelesen).</summary>
public sealed class ServerState
{
    private int _requestCount;
    private volatile bool _fail;
    private volatile bool _verbose;

    public bool Fail
    {
        get => _fail;
        set => _fail = value;
    }

    public bool Verbose
    {
        get => _verbose;
        set => _verbose = value;
    }

    public int NextRequestNumber() => Interlocked.Increment(ref _requestCount);
}
