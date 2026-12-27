using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Client.Console;

class Program
{
    static async Task Main()
    {
        System.Console.Write("Введите имя: ");
        string? name = System.Console.ReadLine();
        if (string.IsNullOrWhiteSpace(name)) { System.Console.WriteLine("Имя не может быть пустым."); return; }

        System.Console.Write("Введите email (можно пусто): ");
        string? email = System.Console.ReadLine() ?? string.Empty;

        var client = new TcpClient();
        await client.ConnectAsync("127.0.0.1", 8888);

        NetworkStream stream = client.GetStream();
        var reader = new StreamReader(stream, Encoding.UTF8);
        var writer = new StreamWriter(stream, Encoding.UTF8) { AutoFlush = true };

        await writer.WriteLineAsync(DotAndGame.Shared.Crypto.Encrypt(JsonSerializer.Serialize(new GameMessage
        {
            Type = "Join",
            Name = name,
            Email = email
        })));

        _ = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    string? line = await reader.ReadLineAsync();
                    if (line is null) break;
                    try
                    {
                        var msg = JsonSerializer.Deserialize<GameMessage>(DotAndGame.Shared.Crypto.Decrypt(line));
                        if (msg is null) continue;
                        PrintMessage(msg);
                    }
                    catch { System.Console.WriteLine(line); }
                }
            }
            catch (Exception ex) { System.Console.WriteLine($"Ошибка чтения: {ex.Message}"); }
        });

        System.Console.WriteLine("Команды: start | cat | next | skip | skipdisc | reveal <Type> | vote <PlayerId> | chat <text> | leader <PlayerId> | quit");
        while (true)
        {
            string? input = System.Console.ReadLine();
            if (input is null) break;
            input = input.Trim();
            if (input == "quit") break;
            if (string.IsNullOrWhiteSpace(input)) continue;

            GameMessage msg;
            if (input == "start") msg = new() { Type = "StartGameRequest" };
            else if (input == "cat") msg = new() { Type = "SelectCatastrophe", CatastropheId = "random" };
            else if (input == "next") msg = new() { Type = "StartNextRound" };
            else if (input == "skip") msg = new() { Type = "SkipTurn" };
            else if (input == "skipdisc") msg = new() { Type = "SkipDiscussion" };
            else if (input.StartsWith("reveal ")) msg = new() { Type = "RevealCard", CardType = input.Substring(7).Trim() };
            else if (input.StartsWith("vote ")) msg = new() { Type = "Vote", TargetPlayerId = input.Substring(5).Trim() };
            else if (input.StartsWith("chat ")) msg = new() { Type = "Chat", Text = input.Substring(5) };
            else if (input.StartsWith("leader ")) msg = new() { Type = "TransferLeader", TargetPlayerId = input.Substring(7).Trim() };
            else { System.Console.WriteLine("Неизвестная команда"); continue; }

            await writer.WriteLineAsync(DotAndGame.Shared.Crypto.Encrypt(JsonSerializer.Serialize(msg)));
        }

        client.Dispose();
    }

    static void PrintMessage(GameMessage m)
    {
        switch (m.Type)
        {
            case "Players":
                System.Console.WriteLine($"[Players] {string.Join(", ", (m.Players ?? []).Select(p => $"{p.Name}{(p.IsLeader ? "*" : "")}{(p.IsAlive ? "" : "(X)")} [{p.Id[..Math.Min(6, p.Id.Length)]}]"))}");
                break;
            case "StartGame":
                System.Console.WriteLine($"[StartGame] Раунд {m.Round}");
                break;
            case "CatastropheSelected": System.Console.WriteLine($"[Катастрофа] {m.CatastropheText}"); break;
            case "Countdown": System.Console.WriteLine($"[Countdown] {m.CountdownValue}"); break;
            case "PhaseChanged": System.Console.WriteLine($"[Фаза] {m.Phase}"); break;
            case "TurnChanged": System.Console.WriteLine($"[Ход] {m.ActivePlayerId} (30 сек)"); break;
            case "Timer": if (m.SecondsLeft <= 5) System.Console.WriteLine($"[Таймер] {m.SecondsLeft}"); break;
            case "BunkerPair": System.Console.WriteLine($"[Пара] Бункер: {m.BunkerText} | Угроза: {m.ThreatText}"); break;
            case "CardRevealed": System.Console.WriteLine($"[Карта] {m.PlayerId}: {m.CardType} = {m.Value}"); break;
            case "SkipDiscussionVotes": System.Console.WriteLine($"[Скип обсуждения] {m.SkipVotesCount}/{m.TotalPlayers}"); break;
            case "VoteResult": System.Console.WriteLine($"[Голосование] Изгнан: {m.EliminatedPlayerId}"); break;
            case "RoundChanged": System.Console.WriteLine($"[Раунд] {m.Round}"); break;
            case "ChatMessage": System.Console.WriteLine($"[Чат] {m.Name}: {m.Text}"); break;
            case "ChatDenied": System.Console.WriteLine($"[Чат] {m.Text}"); break;
            case "GameOver": System.Console.WriteLine($"[Финал] Победители: {string.Join(", ", m.Winners ?? [])}"); break;
            case "Disconnected": System.Console.WriteLine("[Соединение прервано]"); break;
        }
    }
}
