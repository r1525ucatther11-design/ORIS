using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace DotAndGame.Server;

class Program
{
    private static readonly ConcurrentDictionary<string, ClientInfo> Clients = new();

    static async Task Main()
    {
        int port = 8888;
        var listener = new TcpListener(IPAddress.Any, port);
        listener.Start();

        Console.WriteLine($"Сервер запущен на порту {port}");

        while (true)
        {
            TcpClient tcpClient = await listener.AcceptTcpClientAsync();
            _ = HandleClientAsync(tcpClient);
        }
    }

    private static async Task HandleClientAsync(TcpClient tcpClient)
    {
        string? userName = null;
        try
        {
            NetworkStream stream = tcpClient.GetStream();
            var reader = new StreamReader(stream, Encoding.UTF8);
            var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

            userName = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(userName))
            {
                tcpClient.Dispose();
                return;
            }

            var info = new ClientInfo(tcpClient, writer);
            if (!Clients.TryAdd(userName, info))
            {
                await writer.WriteLineAsync($"Имя {userName} уже занято.");
                tcpClient.Dispose();
                return;
            }

            Console.WriteLine($"{userName} подключился");
            await BroadcastAsync($"{userName} вошёл в чат", null);

            while (true)
            {
                string? message = await reader.ReadLineAsync();
                if (message is null) break;
                Console.WriteLine($"{userName}: {message}");
                await BroadcastAsync($"{userName}: {message}", null);
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка клиента {userName}: {ex.Message}");
        }
        finally
        {
            if (userName != null && Clients.TryRemove(userName, out var info))
            {
                info.Client.Dispose();
                Console.WriteLine($"{userName} отключился");
                await BroadcastAsync($"{userName} покинул чат", null);
            }
        }
    }

    private static async Task BroadcastAsync(string message, string? excludeUser)
    {
        foreach (var kv in Clients)
        {
            if (kv.Key == excludeUser) continue;
            try
            {
                await kv.Value.Writer.WriteLineAsync(message);
            }
            catch
            {
                Clients.TryRemove(kv.Key, out _);
            }
        }
    }

    private sealed record ClientInfo(TcpClient Client, StreamWriter Writer);
}
