using System.Net;
using System.Net.Sockets;
using System.Text;

namespace UniGetUI.Tests;

internal sealed class LoopbackHttpServer : IDisposable
{
    private readonly TcpListener listener = new(IPAddress.Loopback, 0);
    private readonly CancellationTokenSource cancellation = new();
    private readonly Task requests;
    private readonly IReadOnlyDictionary<string, byte[]> files;

    public LoopbackHttpServer(IReadOnlyDictionary<string, byte[]> files)
    {
        this.files = files;
        listener.Start();
        requests = ServeAsync(cancellation.Token);
    }

    public Uri GetUri(string file) => new($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}/{file}");

    private async Task ServeAsync(CancellationToken token)
    {
        try
        {
            while (true)
            {
                using TcpClient client = await listener.AcceptTcpClientAsync(token);
                using NetworkStream stream = client.GetStream();
                using StreamReader reader = new(stream, leaveOpen: true);
                string? request = await reader.ReadLineAsync(token);
                if (request is null)
                    continue;

                while (await reader.ReadLineAsync(token) is { Length: > 0 })
                {
                }

                string[] parts = request.Split(' ');
                bool found = files.TryGetValue(parts[1].TrimStart('/'), out byte[]? body);
                string status = found ? "200 OK" : "404 Not Found";
                await stream.WriteAsync(Encoding.ASCII.GetBytes(
                    $"HTTP/1.1 {status}\r\nContent-Type: image/png\r\nContent-Length: {body?.Length ?? 0}\r\nConnection: close\r\n\r\n"), token);
                if (body is not null && parts[0] != "HEAD")
                    await stream.WriteAsync(body, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
    }

    public void Dispose()
    {
        cancellation.Cancel();
        try
        {
            requests.GetAwaiter().GetResult();
        }
        finally
        {
            listener.Stop();
            cancellation.Dispose();
        }
    }
}
