using System;
using System.IO;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using ShotPost.Models;

namespace ShotPost.Services;

/// <summary>The server did not respond with HTTP 2xx.</summary>
public sealed class SyncServerException(string message) : Exception(message);

/// <summary>Sends payloads via POST to the server address configured in the settings.</summary>
public static class ServerClient
{
    public static readonly JsonSerializerOptions JsonOptions = new();

    /// <summary>Error code of the server when it does not recognise the Meyton database.</summary>
    private const string SourceNotConfirmedCode = "SOURCE_NOT_CONFIRMED";

    // No automatic redirects: .NET would turn the POST into a GET without a body, and a
    // 2xx response from the target page would look like a successful sync.
    private static readonly HttpClient Http = new(
        new SocketsHttpHandler { AllowAutoRedirect = false }
    )
    {
        Timeout = TimeSpan.FromSeconds(30),
    };

    /// <exception cref="SyncServerException">
    /// Response without a success status, a redirect, or an invalid extra header.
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

        // ResponseHeadersRead: the body of an error response is only read partially (ReadShortBodyAsync).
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

        var body = await ReadShortBodyAsync(response.Content, ct);
        var hint = status switch
        {
            409 when body.Contains(SourceNotConfirmedCode, StringComparison.Ordinal) =>
                "Der Server erkennt diese Meyton-Datenbank nicht wieder und hat nichts gespeichert. Prüfe zuerst den Datenbanknamen unter Einstellungen › Datenbank. Stimmt er, muss ein Administrator die Datenbank im Dashboard unter „Schützen“ bestätigen.",
            401 or 403 =>
                "Der Server hat den Zugang abgelehnt. Prüfe den Zugangsschlüssel unter Einstellungen › Server.",
            404 =>
                "Unter dieser Server-Adresse wurde nichts gefunden. Prüfe die Adresse unter Einstellungen › Server.",
            >= 500 =>
                "Der Server hat einen Fehler gemeldet. Versuche es später erneut oder wende dich an den Server-Betreiber.",
            _ => "Der Server hat die Daten nicht angenommen.",
        };
        throw new SyncServerException(
            $"{hint} (Server: {status} {response.ReasonPhrase}"
                + (body.Length > 0 ? $": {body})" : ")")
        );
    }

    /// <summary>
    /// Reads at most 200 characters of the error response. HTML error pages are omitted; in the
    /// UI they would just be unreadable source code.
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
