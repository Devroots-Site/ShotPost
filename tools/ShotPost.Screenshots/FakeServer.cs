using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace ShotPost.Screenshots;

/// <summary>Minimal sync target on a free local port: answers every request with <see cref="StatusCode"/>.</summary>
public sealed class FakeServer : IDisposable
{
    private readonly HttpListener _listener = new();

    public FakeServer()
    {
        var port = FreePort();
        _listener.Prefixes.Add($"http://localhost:{port}/");
        _listener.Start();
        Url = $"http://localhost:{port}/sync";
        _ = Task.Run(LoopAsync);
    }

    public string Url { get; }

    /// <summary>Response status; e.g. 503 to show a failed sync.</summary>
    public int StatusCode { get; set; } = 200;

    public void Dispose() => _listener.Close();

    private async Task LoopAsync()
    {
        while (_listener.IsListening)
        {
            HttpListenerContext context;
            try
            {
                context = await _listener.GetContextAsync();
            }
            catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException)
            {
                return;
            }

            using (var reader = new StreamReader(context.Request.InputStream))
                await reader.ReadToEndAsync();
            context.Response.StatusCode = StatusCode;
            context.Response.Close();
        }
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }
}
