using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>Der Server hat nicht mit HTTP 2xx geantwortet.</summary>
public sealed class SyncServerException(string message) : Exception(message);

/// <summary>Sendet Payloads per POST an die in den Einstellungen hinterlegte Server-Adresse.</summary>
public static class ServerClient
{
    public static readonly JsonSerializerOptions JsonOptions = new();

    // Keine automatischen Umleitungen: .NET wuerde aus dem POST ein GET ohne Body machen, und eine
    // 2xx-Antwort der Zielseite saehe wie ein erfolgreicher Sync aus.
    private static readonly HttpClient Http = new(
        new SocketsHttpHandler { AllowAutoRedirect = false }
    )
    {
        Timeout = TimeSpan.FromSeconds(30),
    };

    /// <exception cref="SyncServerException">
    /// Antwort ohne Erfolgsstatus, Umleitung oder ungueltiger Zusatz-Header.
    /// </exception>
    public static async Task PostAsync(AppSettings settings, object payload, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ServerUrl.Trim())
        {
            Content = JsonContent.Create(payload, options: JsonOptions),
        };

        var headerName = settings.ServerHeaderName.Trim();
        if (
            headerName.Length > 0
            && !request.Headers.TryAddWithoutValidation(headerName, settings.ServerHeaderValue)
        )
            throw new SyncServerException(
                $"Der Header '{headerName}' ist ungültig oder nicht erlaubt und wurde nicht gesendet."
            );

        // ResponseHeadersRead: der Body einer Fehlerantwort wird nur begrenzt gelesen (ReadShortBodyAsync).
        using var response = await Http.SendAsync(
            request,
            HttpCompletionOption.ResponseHeadersRead,
            ct
        );
        if (response.IsSuccessStatusCode)
            return;

        var status = (int)response.StatusCode;
        if (status is >= 300 and < 400)
            throw new SyncServerException(
                $"Der Server leitet auf eine andere Adresse um ({status} nach {response.Headers.Location}). "
                    + "Bitte die Server-Adresse unter Einstellungen › Server anpassen."
            );

        var hint = status switch
        {
            401 or 403 =>
                "Der Server hat den Zugang abgelehnt. Prüfe den Zugangsschlüssel unter Einstellungen › Server.",
            404 =>
                "Unter dieser Server-Adresse wurde nichts gefunden. Prüfe die Adresse unter Einstellungen › Server.",
            >= 500 =>
                "Der Server hat einen Fehler gemeldet. Versuche es später erneut oder wende dich an den Server-Betreiber.",
            _ => "Der Server hat die Daten nicht angenommen.",
        };
        var body = await ReadShortBodyAsync(response.Content, ct);
        throw new SyncServerException(
            $"{hint} (Server: {status} {response.ReasonPhrase}"
                + (body.Length > 0 ? $": {body})" : ")")
        );
    }

    /// <summary>
    /// Liest hoechstens 200 Zeichen der Fehlerantwort. HTML-Fehlerseiten werden weggelassen, sie
    /// waeren in der Oberflaeche nur unlesbarer Quelltext.
    /// </summary>
    private static async Task<string> ReadShortBodyAsync(HttpContent content, CancellationToken ct)
    {
        const int MaxChars = 200;
        var mediaType = content.Headers.ContentType?.MediaType ?? "";
        if (mediaType.Contains("html", StringComparison.OrdinalIgnoreCase))
            return "";

        await using var stream = await content.ReadAsStreamAsync(ct);
        using var reader = new StreamReader(stream);
        var buffer = new char[MaxChars + 1];
        var read = await reader.ReadBlockAsync(buffer.AsMemory(), ct);
        var text = new string(buffer, 0, Math.Min(read, MaxChars)).Trim();
        return read > MaxChars ? text + "…" : text;
    }
}
