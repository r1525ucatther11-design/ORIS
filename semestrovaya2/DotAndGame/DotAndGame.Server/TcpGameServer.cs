using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public class TcpGameServer
{
    private readonly TcpListener _listener = new(IPAddress.Any, 8888);
    private readonly ConcurrentDictionary<string, ClientHandler> _clients = new();
    private readonly GameState _state = new();
    private bool _timerRunning;
    private int _circleStartIndex = -1;

    public GameState State => _state;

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

    public void Register(string playerId, ClientHandler handler) => _clients[playerId] = handler;
    public void Unregister(string playerId) => _clients.TryRemove(playerId, out _);

    public async Task BroadcastAsync(GameMessage message)
    {
        string json = JsonSerializer.Serialize(message);
        foreach (var kv in _clients)
        {
            try { await kv.Value.SendAsync(json); }
            catch { _clients.TryRemove(kv.Key, out _); }
        }
    }

    public async Task SendToAsync(ClientHandler handler, GameMessage message)
        => await handler.SendAsync(JsonSerializer.Serialize(message));

    public async Task StartPhaseTimerAsync()
    {
        if (_timerRunning) return;
        _timerRunning = true;

        _ = Task.Run(async () =>
        {
            try
            {
                while (true)
                {
                    await Task.Delay(1000);
                    if (!_state.IsGameStarted || _state.IsGameOver) break;

                    var phase = _state.Phase;

                    if (phase == GamePhase.Countdown)
                    {
                        bool movedToSpeaking = _state.TickCountdown();
                        await BroadcastAsync(new GameMessage { Type = "Countdown", CountdownValue = _state.CountdownValue });

                        if (_state.Phase == GamePhase.CardsReview)
                        {
                            await BroadcastAsync(new GameMessage
                            {
                                Type = "PhaseChanged", Phase = "CardsReview",
                                SecondsLeft = _state.SecondsLeft, Round = _state.CurrentRound,
                                TotalPlayers = _state.AliveCount
                            });
                            await BroadcastAsync(new GameMessage
                            {
                                Type = "ChatMessage", Name = "LOG",
                                Text = "Раунд 1. Изучите свои карты (2 минуты)"
                            });
                        }
                        else if (_state.Phase == GamePhase.FinalDiscussion)
                        {
                            await BroadcastAsync(new GameMessage
                            {
                                Type = "PhaseChanged", Phase = "FinalDiscussion",
                                SecondsLeft = _state.SecondsLeft,
                                TotalPlayers = _state.AliveCount,
                                SkipVotesCount = 0
                            });
                            await BroadcastAsync(new GameMessage
                            {
                                Type = "ChatMessage", Name = "LOG",
                                Text = "НАЧАЛСЯ ФИНАЛ! Даётся 5 минут на обсуждение — кто не достоин остаться в бункере?"
                            });
                        }
                        else if (movedToSpeaking)
                        {
                            await StartSpeakingFromReviewAsync();
                        }
                        continue;
                    }

                    if (phase == GamePhase.CardsReview || phase == GamePhase.Speaking ||
                        phase == GamePhase.Discussion || phase == GamePhase.FinalDiscussion ||
                        phase == GamePhase.TieBreakDiscussion || phase == GamePhase.FinalVoting)
                    {
                        _state.TickSeconds();

                        if (phase == GamePhase.CardsReview ||
                            (phase == GamePhase.Speaking && _state.SpeakingTimerActive) ||
                            phase == GamePhase.Discussion ||
                            phase == GamePhase.FinalDiscussion ||
                            phase == GamePhase.TieBreakDiscussion ||
                            phase == GamePhase.FinalVoting)
                        {
                            await BroadcastAsync(new GameMessage { Type = "Timer", SecondsLeft = _state.SecondsLeft });
                        }

                        if (_state.SecondsLeft > 0) continue;

                        if (phase == GamePhase.CardsReview)
                        {
                            await StartSpeakingFromReviewAsync();
                        }
                        else if (phase == GamePhase.Speaking)
                        {
                            if (!_state.SpeakingTimerActive) continue;
                            await AdvanceTurnAsync();
                        }
                        else if (phase == GamePhase.Discussion)
                        {
                            await AfterDiscussionEndedAsync();
                        }
                        else if (phase == GamePhase.FinalDiscussion || phase == GamePhase.TieBreakDiscussion)
                        {
                            await StartFinalVotingAsync();
                        }
                        else if (phase == GamePhase.FinalVoting)
                        {
                            await BroadcastAsync(new GameMessage { Type = "ChatMessage", Name = "LOG", Text = "Время голосования вышло." });
                        }
                    }
                }
            }
            finally { _timerRunning = false; }
        });
    }

    public async Task StartSpeakingFromReviewAsync()
    {
        _circleStartIndex = -1;
        if (_state.Phase != GamePhase.Speaking)
            _state.BeginSpeaking();

        var active = _state.ActivePlayerId;
        var activeName = _state.GetPlayers().FirstOrDefault(p => p.Id == active)?.Name ?? "?";

        string hint = _state.CurrentRound == 1
            ? $"Раунд 1. Ходит {activeName} — обязательно открой Суперсилу и аргументируй"
            : $"Раунд {_state.CurrentRound}. Ходит {activeName} — открой {_state.CurrentRound}-ю карту и аргументируй";

        await BroadcastAsync(new GameMessage { Type = "PhaseChanged", Phase = "Speaking", SecondsLeft = 0, Round = _state.CurrentRound });
        await BroadcastAsync(new GameMessage { Type = "ChatMessage", Name = "LOG", Text = hint });
        await BroadcastAsync(new GameMessage { Type = "TurnChanged", ActivePlayerId = active, SecondsLeft = 0 });
    }

    public async Task AdvanceTurnAsync()
    {
        var alive = _state.GetPlayers().Where(p => p.IsAlive).ToList();
        if (alive.Count == 0) return;

        if (_circleStartIndex < 0)
            _circleStartIndex = alive.FindIndex(p => p.Id == _state.ActivePlayerId);
        if (_circleStartIndex < 0) _circleStartIndex = 0;

        string? next = _state.NextActivePlayer();
        if (next is null) return;

        int currentIdx = alive.FindIndex(p => p.Id == next);
        if (currentIdx == _circleStartIndex)
        {
            _state.BeginDiscussion(60);
            await BroadcastAsync(new GameMessage { Type = "ChatMessage", Name = "LOG", Text = "Обсуждение (1 минута) — все могут писать в чат" });
            await BroadcastAsync(new GameMessage
            {
                Type = "PhaseChanged", Phase = "Discussion", SecondsLeft = 60,
                SkipVotesCount = 0, TotalPlayers = _state.AliveCount
            });
            return;
        }

        var nextName = alive.FirstOrDefault(p => p.Id == next)?.Name ?? "?";
        string turnHint = _state.CurrentRound == 1
            ? $"Раунд 1. Ходит {nextName} — обязательно открой Суперсилу и аргументируй"
            : $"Раунд {_state.CurrentRound}. Ходит {nextName} — открой {_state.CurrentRound}-ю карту и аргументируй";

        await BroadcastAsync(new GameMessage { Type = "PhaseChanged", Phase = "Speaking", SecondsLeft = 0, Round = _state.CurrentRound });
        await BroadcastAsync(new GameMessage { Type = "ChatMessage", Name = "LOG", Text = turnHint });
        await BroadcastAsync(new GameMessage { Type = "TurnChanged", ActivePlayerId = next, SecondsLeft = 0 });
    }

    public async Task AfterDiscussionEndedAsync()
    {
        _circleStartIndex = -1;

        if (_state.Phase == GamePhase.TieBreakDiscussion || _state.Phase == GamePhase.FinalDiscussion)
        {
            await StartFinalVotingAsync();
            return;
        }

        _state.BeginAwaitLeaderNextRound();

        if (_state.CurrentRound < _state.FinalRoundNumber)
        {
            await BroadcastAsync(new GameMessage
            {
                Type = "PhaseChanged", Phase = "AwaitLeaderNextRound",
                Round = _state.CurrentRound
            });
            await BroadcastAsync(new GameMessage
            {
                Type = "ChatMessage", Name = "LOG",
                Text = $"Лидер скоро начнёт {_state.CurrentRound + 1} раунд"
            });
            return;
        }

        await BroadcastAsync(new GameMessage
        {
            Type = "PhaseChanged", Phase = "AwaitLeaderNextRound",
            Round = _state.CurrentRound
        });
        await BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage", Name = "LOG",
            Text = "Лидер скоро начнёт ФИНАЛ"
        });
    }

    public async Task StartFinalVotingAsync()
    {
        _state.BeginFinalVoting(60);
        await BroadcastAsync(new GameMessage
        {
            Type = "PhaseChanged", Phase = "FinalVoting", SecondsLeft = 60, Round = _state.CurrentRound
        });
        await BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage", Name = "LOG", Text = "ФИНАЛЬНОЕ ГОЛОСОВАНИЕ (1 минута): кто должен покинуть бункер?"
        });
    }
}
