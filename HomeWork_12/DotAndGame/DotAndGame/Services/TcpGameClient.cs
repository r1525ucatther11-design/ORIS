using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Services;

public sealed class TcpGameClient : IDisposable
{
    private TcpClient? _client;
    private StreamReader? _reader;
    private StreamWriter? _writer;

    public event Action<GameMessage>? MessageReceived;

    public async Task ConnectAsync(string host, int port, string userName)
    {
        if (_client is not null) throw new InvalidOperationException("Уже подключён.");

        var client = new TcpClient();
        await client.ConnectAsync(host, port);

        NetworkStream stream = client.GetStream();
        var reader = new StreamReader(stream, Encoding.UTF8);
        var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

        _client = client;
        _reader = reader;
        _writer = writer;

        var join = new GameMessage { Type = "Join", Name = userName };
        await writer.WriteLineAsync(JsonSerializer.Serialize(join));

        _ = ReceiveLoopAsync();
    }

    public async Task SendPointAsync(float x, float y)
    {
        if (_writer is null) throw new InvalidOperationException("Нет подключения.");

        var msg = new GameMessage { Type = "PlacePoint", X = x, Y = y };
        await _writer.WriteLineAsync(JsonSerializer.Serialize(msg));
    }

    private async Task ReceiveLoopAsync()
    {
        try
        {
            while (_reader is not null)
            {
                string? line = await _reader.ReadLineAsync();
                if (line is null) break;

                GameMessage? msg = JsonSerializer.Deserialize<GameMessage>(line);
                if (msg is null) continue;

                MessageReceived?.Invoke(msg);
            }
        }
        catch (IOException)
        {
            MessageReceived?.Invoke(new GameMessage { Type = "Disconnected" });
        }
        catch (ObjectDisposedException) { }
    }

    public void Dispose()
    {
        _reader?.Dispose();
        _writer?.Dispose();
        _client?.Dispose();
        _reader = null;
        _writer = null;
        _client = null;
    }
}
