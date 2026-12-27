using System.Net.Sockets;
using System.Text;

namespace DotAndGame.Client.Console;

class Program
{
    static async Task Main()
    {
        System.Console.Write("Введите имя: ");
        string? userName = System.Console.ReadLine();
        if (string.IsNullOrWhiteSpace(userName))
        {
            System.Console.WriteLine("Имя не может быть пустым.");
            return;
        }

        var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", 8888);

        NetworkStream stream = client.GetStream();
        var reader = new StreamReader(stream, Encoding.UTF8);
        var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

        await writer.WriteLineAsync(userName);

        _ = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    string? message = await reader.ReadLineAsync();
                    if (message is null) break;
                    System.Console.WriteLine(message);
                }
            }
            catch (Exception ex)
            {
                System.Console.WriteLine($"Ошибка чтения: {ex.Message}");
            }
        });

        while (true)
        {
            string? message = System.Console.ReadLine();
            if (message is null) break;
            await writer.WriteLineAsync(message);
        }

        client.Dispose();
    }
}
