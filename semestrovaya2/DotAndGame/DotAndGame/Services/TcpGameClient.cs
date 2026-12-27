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

    public async Task ConnectAsync(string host, int port, string userName, string email = "")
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

        await SendAsync(new GameMessage { Type = "Join", Name = userName, Email = email });
        _ = ReceiveLoopAsync();
    }

    private async Task SendAsync(GameMessage msg)
    {
        if (_writer is null) throw new InvalidOperationException("Нет подключения.");
        await _writer.WriteLineAsync(DotAndGame.Shared.Crypto.Encrypt(JsonSerializer.Serialize(msg)));
    }

    public Task SendStartGameAsync() => SendAsync(new GameMessage { Type = "StartGameRequest" });
    public Task SendSelectCatastropheAsync(string id = "random") => SendAsync(new GameMessage { Type = "SelectCatastrophe", CatastropheId = id });
    public Task SendStartNextRoundAsync() => SendAsync(new GameMessage { Type = "StartNextRound" });
    public Task SendSkipTurnAsync() => SendAsync(new GameMessage { Type = "SkipTurn" });
    public Task SendSkipStudyAsync() => SendAsync(new GameMessage { Type = "SkipStudy" });
    public Task SendSkipDiscussionAsync() => SendAsync(new GameMessage { Type = "SkipDiscussion" });
    public Task SendTransferLeaderAsync(string targetPlayerId) => SendAsync(new GameMessage { Type = "TransferLeader", TargetPlayerId = targetPlayerId });
    public Task SendRevealCardAsync(string cardType) => SendAsync(new GameMessage { Type = "RevealCard", CardType = cardType });
    public Task SendVoteAsync(string targetPlayerId) => SendAsync(new GameMessage { Type = "Vote", TargetPlayerId = targetPlayerId });
    public Task SendChatAsync(string text) => SendAsync(new GameMessage { Type = "Chat", Text = text });
    public Task SendChangeMusicAsync() => SendAsync(new GameMessage { Type = "ChangeMusic" });

    private async Task ReceiveLoopAsync()
    {
        try
        {
            while (_reader is not null)
            {
                string? line = await _reader.ReadLineAsync();
                if (line is null) break;

                GameMessage? msg = JsonSerializer.Deserialize<GameMessage>(DotAndGame.Shared.Crypto.Decrypt(line));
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
