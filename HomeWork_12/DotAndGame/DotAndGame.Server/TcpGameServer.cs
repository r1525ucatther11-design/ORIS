using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public class TcpGameServer
{
    private readonly TcpListener _listener = new(IPAddress.Any, 8888);
    private readonly ConcurrentDictionary<string, ClientHandler> _clients = new();
    private readonly GameState _state = new();

    public async Task StartAsync()
    {
        _listener.Start();
        Console.WriteLine("Сервер запущен на порту 8888");

        while (true)
        {
            TcpClient tcp = await _listener.AcceptTcpClientAsync();
            var handler = new ClientHandler(tcp, this);
            _ = handler.RunAsync();
        }
    }

    public void Register(string playerId, ClientHandler handler)
    {
        _clients[playerId] = handler;
    }

    public void Unregister(string playerId)
    {
        _clients.TryRemove(playerId, out _);
    }

    public async Task BroadcastAsync(GameMessage message)
    {
        string json = JsonSerializer.Serialize(message);
        foreach (var kv in _clients)
        {
            try
            {
                await kv.Value.SendAsync(json);
            }
            catch
            {
                _clients.TryRemove(kv.Key, out _);
            }
        }
    }

    public async Task SendToAsync(ClientHandler handler, GameMessage message)
    {
        await handler.SendAsync(JsonSerializer.Serialize(message));
    }

    public GameState State => _state;
}
