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

    public Player? Player => _player;

    public async Task RunAsync()
    {
        try
        {
            while (true)
            {
                string? line = await _reader.ReadLineAsync();
                if (line is null) break;

                GameMessage? message = JsonSerializer.Deserialize<GameMessage>(DotAndGame.Shared.Crypto.Decrypt(line));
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
                var id = _player.Id;
                var name = _player.Name;
                _player = null;
                _server.Unregister(id);
                var players = _server.State.RemovePlayer(id);
                await _server.BroadcastAsync(new GameMessage
                {
                    Type = "Players",
                    Players = players
                });
                await _server.BroadcastAsync(new GameMessage
                {
                    Type = "ChatMessage",
                    Name = "LOG",
                    Text = $"{name} покинул игру"
                });
            }
            _tcp.Dispose();
        }
    }

    private async Task HandleAsync(GameMessage message)
    {
        switch (message.Type)
        {
            case "Join": await HandleJoinAsync(message); break;
            case "Leave": await HandleLeaveAsync(); break;
            case "StartGameRequest": await HandleStartGameRequestAsync(); break;
            case "SelectCatastrophe": await HandleSelectCatastropheAsync(message); break;
            case "StartNextRound": await HandleStartNextRoundAsync(); break;
            case "RevealCard": await HandleRevealCardAsync(message); break;
            case "SkipTurn": await HandleSkipTurnAsync(); break;
            case "SkipDiscussion": await HandleSkipDiscussionAsync(); break;
            case "SkipStudy": await HandleSkipStudyAsync(); break;
            case "Vote": await HandleVoteAsync(message); break;
            case "Chat": await HandleChatAsync(message); break;
            case "TransferLeader": await HandleTransferLeaderAsync(message); break;
            case "ChangeMusic": await HandleChangeMusicAsync(); break;
        }
    }

    private async Task HandleJoinAsync(GameMessage message)
    {
        if (string.IsNullOrWhiteSpace(message.Name)) return;

        if (_server.State.IsFull())
        {
            await _server.SendToAsync(this, new GameMessage
            {
                Type = "JoinDenied",
                Text = "Комната переполнена (максимум 4 игрока)."
            });
            return;
        }

        var (player, players) = _server.State.AddPlayer(message.Name, message.Email ?? string.Empty);
        _player = player;
        _server.Register(player.Id, this);

        await _server.SendToAsync(this, new GameMessage
        {
            Type = "Players",
            Players = players
        });

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "Players",
            Players = players
        });

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            Name = "LOG",
            Text = $"{player.Name} подключился"
        });
    }

    private async Task HandleLeaveAsync()
    {
        if (_player is null) return;

        var id = _player.Id;
        var name = _player.Name;
        _player = null;

        _server.Unregister(id);
        var players = _server.State.RemovePlayer(id);

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "Players",
            Players = players
        });

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            Name = "LOG",
            Text = $"{name} покинул игру"
        });
    }

    private async Task HandleStartGameRequestAsync()
    {
        if (_player is null || !_player.IsLeader) return;
        if (!_server.State.CanStartGame()) return;

        var started = _server.State.StartGame();

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "StartGame",
            Players = started,
            Round = _server.State.CurrentRound,
            Phase = "CatastropheSelect",
            SecondsLeft = 0
        });
    }

    private async Task HandleSelectCatastropheAsync(GameMessage message)
    {
        if (_player is null || !_player.IsLeader) return;
        if (_server.State.Phase != GamePhase.CatastropheSelect) return;

        var random = CardDatabase.Catastrophes[Random.Shared.Next(CardDatabase.Catastrophes.Count)];
        var c = _server.State.SelectCatastrophe(random.Id);
        if (c is null) return;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "CatastropheSelected",
            CatastropheId = c.Id,
            CatastropheText = c.Text
        });

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "PhaseChanged",
            Phase = "Countdown",
            CountdownValue = _server.State.CountdownValue
        });

        _ = _server.StartPhaseTimerAsync();
    }

    private async Task HandleStartNextRoundAsync()
    {
        if (_player is null || !_player.IsLeader) return;
        if (_server.State.Phase != GamePhase.AwaitLeaderNextRound) return;

        if (_server.State.CurrentRound >= _server.State.FinalRoundNumber)
        {
            _server.State.BeginFinalDiscussion(300);
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "PhaseChanged",
                Phase = "FinalDiscussion",
                SecondsLeft = 300,
                TotalPlayers = _server.State.AliveCount,
                SkipVotesCount = 0,
                Round = _server.State.CurrentRound,
                Text = "ФИНАЛ"
            });
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "ChatMessage", Name = "LOG",
                Text = "НАЧАЛСЯ ФИНАЛ! Даётся 5 минут на обсуждение — кто не достоин остаться в бункере?"
            });
            _ = _server.StartPhaseTimerAsync();
            return;
        }

        _server.State.NextRound();
        _server.State.StartNextRoundFlow();
        var pair = _server.State.NextBunkerPair();

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "RoundChanged",
            Round = _server.State.CurrentRound,
            Players = _server.State.GetPlayers(),
            Phase = "Countdown"
        });

        if (pair is not null)
        {
            int r = _server.State.CurrentRound;
            string? bunkerText = null;
            string? threatText = null;
            if (r == 1) bunkerText = pair.Value.Bunker;
            else if (r == 2) bunkerText = pair.Value.Bunker;
            else if (r == 3) threatText = pair.Value.Threat;
            else if (r == 4) threatText = pair.Value.Threat;
            else if (r == 5) bunkerText = pair.Value.Bunker;

            await _server.BroadcastAsync(new GameMessage
            {
                Type = "BunkerPair",
                BunkerText = bunkerText,
                ThreatText = threatText,
                BunkerPairIndex = _server.State.BunkerPairIndex
            });
        }
        await _server.BroadcastAsync(new GameMessage
        {
            Type = "PhaseChanged", Phase = "Countdown",
            CountdownValue = _server.State.CountdownValue,
            Round = _server.State.CurrentRound
        });

        if (_server.State.CurrentRound == 2)
        {
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "ChatMessage", Name = "LOG",
                Text = "Изучили новое исследование: Бункер 2"
            });
        }
        else if (_server.State.CurrentRound == 3)
        {
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "ChatMessage", Name = "LOG",
                Text = "Изучили новое исследование: Угроза 1"
            });
        }

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage", Name = "LOG",
            Text = $"РАУНД {_server.State.CurrentRound}. Откройте {_server.State.CurrentRound}-ю карту на свой выбор"
        });

        _ = _server.StartPhaseTimerAsync();
    }

    private async Task HandleRevealCardAsync(GameMessage message)
    {
        if (_player is null || string.IsNullOrWhiteSpace(message.CardType)) return;

        var (player, card) = _server.State.RevealCard(_player.Id, message.CardType);
        if (player is null || card is null) return;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "CardRevealed",
            PlayerId = player.Id,
            CardType = card.Type,
            Value = card.Value,
            ImageFile = card.ImageFile
        });

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            Name = "LOG",
            Text = $"{player.Name} открыл {card.Type}: {card.Value}"
        });

        // Если это был ход Speaking — открытие завершает ход и запускает таймер 60 сек
        if (_server.State.Phase == GamePhase.Speaking && _server.State.ActivePlayerId == _player.Id)
        {
            _server.State.StartSpeakingTimer();
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "TurnTimerStarted",
                SecondsLeft = 60
            });
        }
    }

    private async Task HandleSkipTurnAsync()
    {
        if (_player is null) return;
        if (!_server.State.SkipTurn(_player.Id)) return;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            Name = "LOG",
            Text = $"{_player.Name} скипнул ход"
        });

        await _server.AdvanceTurnAsync();
    }

    private async Task HandleSkipDiscussionAsync()
    {
        if (_player is null) return;

        bool allSkipped = _server.State.AddSkipDiscussionVote(_player.Id);
        int total = _server.State.AliveCount;
        int count = _server.State.SkipDiscussionVotesCount;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "SkipDiscussionVotes",
            SkipVotesCount = count,
            TotalPlayers = total,
            PlayerId = _player.Id,
            Name = _player.Name
        });

        if (!allSkipped) return;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            Name = "LOG",
            Text = "Обсуждение скипнуто всеми."
        });

        await _server.BroadcastAsync(new GameMessage { Type = "Sound", Text = "skipdiscussion" });
        await _server.AfterDiscussionEndedAsync();
    }

    private async Task HandleVoteAsync(GameMessage message)
    {
        if (_player is null || string.IsNullOrWhiteSpace(message.TargetPlayerId)) return;

        var (eliminatedId, players, gameOver, winners, tieIds, tieBreakNeeded) =
            _server.State.Vote(_player.Id, message.TargetPlayerId);

        if (tieBreakNeeded && tieIds is not null)
        {
            if (_server.State.TieBreakCount >= 1)
            {
                // Повторная ничья — рандом по картам «Профессия»
                var (elimRand, playersRand, winnersRand) = _server.State.ResolveTieByRandom(tieIds);
                await _server.BroadcastAsync(new GameMessage
                {
                    Type = "ChatMessage",
                    Name = "LOG",
                    Text = "ПОВТОРНАЯ НИЧЬЯ. Рандом по картам «Профессия»..."
                });
                await _server.BroadcastAsync(new GameMessage
                {
                    Type = "VoteResult",
                    EliminatedPlayerId = elimRand,
                    Players = playersRand
                });
                await _server.BroadcastAsync(new GameMessage
                {
                    Type = "GameOver",
                    Winners = winnersRand,
                    EliminatedPlayerId = elimRand,
                    Players = playersRand
                });
                return;
            }

            _server.State.IncrementTieBreakCount();
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "TieBreak",
                TieCandidateIds = tieIds,
                Players = players
            });
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "ChatMessage",
                Name = "LOG",
                Text = "НИЧЬЯ! Кандидаты спорят 2 минуты и открывают карты заново"
            });
            _server.State.BeginTieBreakDiscussion(120);
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "PhaseChanged",
                Phase = "TieBreakDiscussion",
                SecondsLeft = 120,
                TotalPlayers = _server.State.AliveCount,
                SkipVotesCount = 0
            });
            return;
        }

        if (eliminatedId is null) return;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "VoteResult",
            EliminatedPlayerId = eliminatedId,
            Players = players
        });

        if (gameOver && winners is not null)
        {
            await _server.BroadcastAsync(new GameMessage
            {
                Type = "GameOver",
                Winners = winners,
                EliminatedPlayerId = eliminatedId,
                Players = players
            });
        }
    }

    private async Task HandleChatAsync(GameMessage message)
    {
        if (_player is null || string.IsNullOrWhiteSpace(message.Text)) return;

        if (!_server.State.CanWriteChat(_player.Id))
        {
            string reason;
            if (_server.State.Phase == GamePhase.Speaking)
            {
                if (_server.State.ActivePlayerId != _player.Id)
                    reason = "Сейчас ход другого игрока.";
                else
                    reason = _server.State.CurrentRound == 1
                        ? "Сначала откройте карту Суперсилу, затем пишите в чат."
                        : $"Сначала откройте любую {_server.State.CurrentRound}-ю карту, затем пишите в чат.";
            }
            else if (_server.State.Phase == GamePhase.FinalVoting)
                reason = "Во время голосования чат недоступен.";
            else
                reason = "Сейчас писать в чат нельзя.";

            await _server.SendToAsync(this, new GameMessage
            {
                Type = "ChatDenied",
                Text = reason
            });
            return;
        }

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            PlayerId = _player.Id,
            Name = _player.Name,
            Text = message.Text
        });
    }

    private async Task HandleTransferLeaderAsync(GameMessage message)
    {
        if (_player is null || string.IsNullOrWhiteSpace(message.TargetPlayerId)) return;
        if (_server.State.Phase != GamePhase.Lobby && _server.State.Phase != GamePhase.AwaitLeaderNextRound) return;
        if (!_server.State.TransferLeader(message.TargetPlayerId)) return;

        var players = _server.State.GetPlayers();
        await _server.BroadcastAsync(new GameMessage
        {
            Type = "Players",
            Players = players
        });
    }


    private async Task HandleSkipStudyAsync()
    {
        if (_player is null) return;
        if (_server.State.Phase != GamePhase.CardsReview) return;

        bool allSkipped = _server.State.AddSkipStudyVote(_player.Id);
        int total = _server.State.AliveCount;
        int count = _server.State.SkipStudyVotesCount;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "SkipStudyVotes",
            SkipVotesCount = count,
            TotalPlayers = total,
            PlayerId = _player.Id,
            Name = _player.Name
        });

        if (!allSkipped) return;

        await _server.BroadcastAsync(new GameMessage { Type = "Sound", Text = "skip_study" });
        await _server.BroadcastAsync(new GameMessage { Type = "Sound", Text = "skipstudy" });
        bool moved = _server.State.ForceEndCardsReview();
        if (!moved) return;

        await _server.BroadcastAsync(new GameMessage
        {
            Type = "ChatMessage",
            Name = "LOG",
            Text = "Изучение карт скипнуто всеми."
        });

        await _server.StartSpeakingFromReviewAsync();
    }

    public async Task SendAsync(string json)
    {
        await _writer.WriteLineAsync(DotAndGame.Shared.Crypto.Encrypt(json));
    }

    private async Task HandleChangeMusicAsync()
    {
        if (_player is null || !_player.IsLeader) return;
        int next = _server.State.NextMusic();
        await _server.BroadcastAsync(new GameMessage { Type = "MusicChanged", MusicIndex = next });
    }
}
