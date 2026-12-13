using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;

namespace HudaGoldenWind;

/// <summary>
/// Lightweight in-process loopback HTTP server (127.0.0.1:&lt;ephemeral-port&gt;)
/// serving embedded UI assets so YouTube's embedded IFrame Player receives a
/// valid http:// origin and strict-origin-when-cross-origin Referer header.
/// Requires zero admin rights, zero disk writes, and zero external ports.
/// </summary>
internal sealed class LocalAssetServer : IDisposable
{
    private readonly TcpListener _listener;
    private readonly CancellationTokenSource _cts = new();
    private readonly byte[] _indexHtmlBytes;
    private readonly byte[] _faviconBytes;
    private readonly Task _acceptTask;

    public string BaseUrl { get; }

    public LocalAssetServer()
    {
        _indexHtmlBytes = LoadEmbeddedResource("HudaGoldenWind.Assets.index.html");
        _faviconBytes = LoadEmbeddedResource("HudaGoldenWind.Assets.app.ico");

        _listener = new TcpListener(IPAddress.Loopback, 0);
        _listener.Start();

        int port = ((IPEndPoint)_listener.LocalEndpoint).Port;
        BaseUrl = $"http://127.0.0.1:{port}/";

        _acceptTask = Task.Run(() => AcceptLoopAsync(_cts.Token));
    }

    private static byte[] LoadEmbeddedResource(string resourceName)
    {
        Assembly asm = Assembly.GetExecutingAssembly();
        using Stream? stream = asm.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException($"Missing embedded resource: {resourceName}");
        }

        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    private async Task AcceptLoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            TcpClient? client = null;
            try
            {
                client = await _listener.AcceptTcpClientAsync(ct).ConfigureAwait(false);
                _ = Task.Run(() => HandleClientAsync(client, ct), ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
                client?.Dispose();
            }
        }
    }

    private async Task HandleClientAsync(TcpClient client, CancellationToken ct)
    {
        using (client)
        {
            try
            {
                client.ReceiveTimeout = 5000;
                client.SendTimeout = 5000;
                using NetworkStream stream = client.GetStream();

                // Read HTTP request header
                byte[] buffer = new byte[4096];
                int bytesRead = await stream.ReadAsync(buffer.AsMemory(0, buffer.Length), ct).ConfigureAwait(false);
                if (bytesRead <= 0)
                {
                    return;
                }

                string requestText = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                string firstLine = requestText.Split("\r\n", 2, StringSplitOptions.None)[0];
                string[] parts = firstLine.Split(' ');
                string path = parts.Length >= 2 ? parts[1] : "/";

                int qIdx = path.IndexOf('?');
                if (qIdx >= 0)
                {
                    path = path[..qIdx];
                }

                byte[] body;
                string contentType;
                string statusLine = "HTTP/1.1 200 OK";

                if (path is "/" or "/index.html")
                {
                    body = _indexHtmlBytes;
                    contentType = "text/html; charset=utf-8";
                }
                else if (path is "/favicon.ico")
                {
                    body = _faviconBytes;
                    contentType = "image/x-icon";
                }
                else if (path is "/health")
                {
                    body = Encoding.UTF8.GetBytes("OK");
                    contentType = "text/plain; charset=utf-8";
                }
                else
                {
                    statusLine = "HTTP/1.1 404 Not Found";
                    body = Encoding.UTF8.GetBytes("Not Found");
                    contentType = "text/plain; charset=utf-8";
                }

                string headers =
                    $"{statusLine}\r\n" +
                    $"Content-Type: {contentType}\r\n" +
                    $"Content-Length: {body.Length}\r\n" +
                    $"Referrer-Policy: strict-origin-when-cross-origin\r\n" +
                    $"Cache-Control: no-store\r\n" +
                    $"Connection: close\r\n\r\n";

                byte[] headerBytes = Encoding.ASCII.GetBytes(headers);
                await stream.WriteAsync(headerBytes, ct).ConfigureAwait(false);
                await stream.WriteAsync(body, ct).ConfigureAwait(false);
                await stream.FlushAsync(ct).ConfigureAwait(false);
            }
            catch
            {
                // Ignore disconnected loopback sockets
            }
        }
    }

    public void Dispose()
    {
        try { _cts.Cancel(); } catch { }
        try { _listener.Stop(); } catch { }
        try { _acceptTask.Wait(TimeSpan.FromMilliseconds(300)); } catch { }
        _cts.Dispose();
    }
}
