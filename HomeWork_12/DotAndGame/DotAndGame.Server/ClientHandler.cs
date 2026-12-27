using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public class ClientHandler
{
    private readonly TcpClient _tcp;
    private readonly TcpGameServer _server;
    private readonly StreamReader _reader;
    private readonly StreamWriter _writer;
    private Player? _player;

    public ClientHandler(TcpClient tcp, TcpGameServer server)
    {
        _tcp = tcp;
        _server = server;
        NetworkStream stream = tcp.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8);
        _writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };
    }

    public async Task RunAsync()
    {
        try
        {
            while (true)
            {
                string? line = await _reader.ReadLineAsync();
                if (line is null) break;

                GameMessage? message = JsonSerializer.Deserialize<GameMessage>(line);
                if (message is null) continue;

                await HandleAsync(message);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
        finally
        {
            if (_player != null)
            {
                _server.Unregister(_player.Id);
                var players = _server.State.RemovePlayer(_player.Id);
                await _server.BroadcastAsync(new GameMessage
                {
                    Type = "Players",
                    Players = players
                });
            }
            _tcp.Dispose();
        }
    }

    private async Task HandleAsync(GameMessage message)
    {
        switch (message.Type)
        {
            case "Join":
                await HandleJoinAsync(message);
                break;
            case "PlacePoint":
                await HandlePlacePointAsync(message);
                break;
        }
    }

    private async Task HandleJoinAsync(GameMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Name)) return;

        var (player, players, points) = _server.State.AddPlayer(message.Name);
        _player = player;
        _server.Register(player.Id, this);

        await _server.SendToAsync(this, new GameMessage
        {
            Type = "GameState",
            Players = players,
            Points = points
        });

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "Players",
            Players = players
        });
    }

    private async Task HandlePlacePointAsync(GameMessage message)
    {
        if (_player is null) return;
        if (!float.IsFinite(message.X) || !float.IsFinite(message.Y)) return;
        if (message.X < 0 || message.X > 1 || message.Y < 0 || message.Y > 1) return;

        var point = _server.State.AddPoint(_player.Id, message.X, message.Y);

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "PointAdded",
            PlayerId = point.PlayerId,
            Color = point.Color,
            X = point.X,
            Y = point.Y
        });
    }

    public async Task SendAsync(string json)
    {
        await _writer.WriteLineAsync(json);
    }
}
