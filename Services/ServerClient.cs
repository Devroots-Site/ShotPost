using System;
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

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    /// <exception cref="SyncServerException">Antwort ohne Erfolgsstatus.</exception>
    public static async Task PostAsync(AppSettings settings, object payload, CancellationToken ct)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, settings.ServerUrl.Trim())
        {
            Content = JsonContent.Create(payload, options: JsonOptions),
        };

        var headerName = settings.ServerHeaderName.Trim();
        if (headerName.Length > 0)
            request.Headers.TryAddWithoutValidation(headerName, settings.ServerHeaderValue);

        using var response = await Http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return;

        var body = await response.Content.ReadAsStringAsync(ct);
        if (body.Length > 200)
            body = body[..200] + "…";
        throw new SyncServerException(
            $"Server antwortet mit {(int)response.StatusCode} {response.ReasonPhrase}"
                + (body.Length > 0 ? $": {body}" : ".")
        );
    }
}
