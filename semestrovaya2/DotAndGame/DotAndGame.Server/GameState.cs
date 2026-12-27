using DotAndGame.Shared;

namespace DotAndGame.Server;

public enum GamePhase
{
    Lobby,
    CatastropheSelect,
    Countdown,
    CardsReview,
    Speaking,
    Discussion,
    AwaitLeaderNextRound,
    FinalDiscussion,
    FinalVoting,
    TieBreakDiscussion,
    GameOver
}

public class GameState
{
    private readonly object _sync = new();
    private readonly List<Player> _players = new();
    private readonly List<string> _winners = new();
    private readonly Dictionary<string, string> _votes = new();
    private readonly HashSet<string> _skipDiscussionVotes = new();
    private readonly HashSet<string> _skipStudyVotes = new();
    private readonly HashSet<string> _revealedThisRound = new();
    private readonly Random _rng = new();

    private bool _gameStarted;
    private bool _gameOver;
    private int _round;
    private string? _leaderId;
    private Catastrophe? _catastrophe;
    private GamePhase _phase = GamePhase.Lobby;
    private string? _activePlayerId;
    private int _secondsLeft;
    private int _countdownValue;
    private int _bunkerPairIndex = -1;
    private bool _speakingTimerActive;
    private int _tieBreakCount;
    private int _musicIndex;
    private bool _countdownToFinal;

    private const int FinalRound = 5;

    // ---------- Лобби ----------
    public (Player Player, List<Player> Players) AddPlayer(string name, string email)
    {
        lock (_sync)
        {
            var player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Email = email,
                IsAlive = true
            };
            _players.Add(player);
            if (_leaderId is null)
            {
                _leaderId = player.Id;
                player.IsLeader = true;
            }
            return (player, _players.ToList());
        }
    }

    public bool IsFull() { lock (_sync) return _players.Count >= 4; }
    public bool CanStartGame() { lock (_sync) return !_gameStarted && _players.Count >= 4; }

    public bool TransferLeader(string newLeaderId)
    {
        lock (_sync)
        {
            var newLeader = _players.FirstOrDefault(p => p.Id == newLeaderId && p.IsAlive);
            if (newLeader is null) return false;
            foreach (var p in _players) p.IsLeader = false;
            newLeader.IsLeader = true;
            _leaderId = newLeaderId;
            return true;
        }
    }

    // ---------- Старт игры ----------
    public List<Player> StartGame()
    {
        lock (_sync)
        {
            _gameStarted = true;
            _gameOver = false;
            _round = 1;
            _tieBreakCount = 0;
            _countdownToFinal = false;
            _winners.Clear();
            _votes.Clear();
            _skipDiscussionVotes.Clear();
            _skipStudyVotes.Clear();
            _revealedThisRound.Clear();
            _phase = GamePhase.CatastropheSelect;
            _secondsLeft = 0;
            _countdownValue = 0;
            _bunkerPairIndex = -1;
            _catastrophe = null;
            _speakingTimerActive = false;

            var profDeck = Shuffle(CardDatabase.Professions);
            var bioDeck = Shuffle(CardDatabase.Biologies);
            var healthDeck = Shuffle(CardDatabase.Health);
            var hobbyDeck = Shuffle(CardDatabase.Hobbies);
            var bagDeck = Shuffle(CardDatabase.Baggage);
            var factDeck = Shuffle(CardDatabase.Facts);
            var superDeck = Shuffle(CardDatabase.Superpowers);

            int pi = 0, bi = 0, hi = 0, hoi = 0, bgi = 0, fi = 0, si = 0;
            foreach (var p in _players)
            {
                p.Cards = new List<CharacterCard>
                {
                    MakeCardFromEntry("Профессия", profDeck[pi++ % profDeck.Count], "professii.png"),
                    MakeCardFromEntry("Биология", bioDeck[bi++ % bioDeck.Count], "biologia.png"),
                    MakeCardFromEntry("Здоровье", healthDeck[hi++ % healthDeck.Count], "zdorovie.png"),
                    MakeCardFromEntry("Хобби", hobbyDeck[hoi++ % hobbyDeck.Count], "hobbi.png"),
                    MakeCardFromEntry("Багаж", bagDeck[bgi++ % bagDeck.Count], "bagazh.png"),
                    MakeCardFromEntry("Факт", factDeck[fi++ % factDeck.Count], "fakty.png"),
                    MakeCardFromEntry("Суперсила", superDeck[si++ % superDeck.Count], "superpower.png")
                };
                p.RevealedCount = 0;
            }
            _activePlayerId = _players.FirstOrDefault(p => p.IsLeader)?.Id ?? _players[0].Id;
            return _players.ToList();
        }
    }

    private CharacterCard MakeCardFromEntry(string type, CardDatabase.CardEntry entry, string image) => new()
    {
        Type = type,
        Value = entry.Value,
        Description = entry.Description,
        Strengths = entry.Strengths,
        Weaknesses = entry.Weaknesses,
        ImageFile = image,
        IsRevealed = false
    };

    private List<T> Shuffle<T>(List<T> source)
    {
        var list = source.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.Next(i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
        return list;
    }

    public Catastrophe? SelectCatastrophe(string catastropheId)
    {
        lock (_sync)
        {
            var c = CardDatabase.Catastrophes.FirstOrDefault(x => x.Id == catastropheId);
            if (c is null) return null;
            _catastrophe = c;
            _phase = GamePhase.Countdown;
            _countdownValue = 5;
            _secondsLeft = 0;
            return c;
        }
    }

    public bool TickCountdown()
    {
        lock (_sync)
        {
            if (_phase != GamePhase.Countdown) return false;
            _countdownValue--;
            if (_countdownValue <= 0)
            {
                _countdownValue = 0;
                _skipStudyVotes.Clear();

                if (_countdownToFinal)
                {
                    _countdownToFinal = false;
                    _phase = GamePhase.FinalDiscussion;
                    _secondsLeft = 300;
                    _skipDiscussionVotes.Clear();
                    _speakingTimerActive = false;
                    return false;
                }

                if (_round == 1)
                {
                    _phase = GamePhase.CardsReview;
                    _secondsLeft = 120;
                    return false;
                }

                BeginSpeakingInternal();
                return true;
            }
            return false;
        }
    }

    private void BeginSpeakingInternal()
    {
        _phase = GamePhase.Speaking;
        _secondsLeft = 0;
        _speakingTimerActive = false;
        _revealedThisRound.Clear();
        _activePlayerId = _players.Where(p => p.IsAlive)
            .OrderBy(p => p.IsLeader ? 0 : 1)
            .FirstOrDefault()?.Id;
    }

    public void BeginSpeaking()
    {
        lock (_sync) BeginSpeakingInternal();
    }

    public bool ForceEndCardsReview()
    {
        lock (_sync)
        {
            if (_phase != GamePhase.CardsReview) return false;
            BeginSpeakingInternal();
            _skipStudyVotes.Clear();
            return true;
        }
    }

    public void StartSpeakingTimer()
    {
        lock (_sync)
        {
            if (_phase != GamePhase.Speaking) return;
            _secondsLeft = 60;
            _speakingTimerActive = true;
        }
    }

    public void BeginDiscussion(int seconds)
    {
        lock (_sync)
        {
            _phase = GamePhase.Discussion;
            _secondsLeft = seconds;
            _skipDiscussionVotes.Clear();
            _speakingTimerActive = false;
        }
    }

    public void BeginFinalDiscussion(int seconds)
    {
        lock (_sync)
        {
            _phase = GamePhase.FinalDiscussion;
            _secondsLeft = seconds;
            _skipDiscussionVotes.Clear();
            _speakingTimerActive = false;
        }
    }

    public void BeginTieBreakDiscussion(int seconds)
    {
        lock (_sync)
        {
            _phase = GamePhase.TieBreakDiscussion;
            _secondsLeft = seconds;
            _skipDiscussionVotes.Clear();
            _speakingTimerActive = false;
        }
    }

    public void BeginFinalVoting(int seconds)
    {
        lock (_sync)
        {
            _phase = GamePhase.FinalVoting;
            _secondsLeft = seconds;
            _votes.Clear();
            _speakingTimerActive = false;
        }
    }

    public void BeginAwaitLeaderNextRound()
    {
        lock (_sync)
        {
            _phase = GamePhase.AwaitLeaderNextRound;
            _secondsLeft = 0;
            _speakingTimerActive = false;
        }
    }

    // ---------- Таймер ----------
    public void TickSeconds()
    {
        lock (_sync)
        {
            if (_phase == GamePhase.Speaking && !_speakingTimerActive) return;
            if (_secondsLeft > 0) _secondsLeft--;
        }
    }

    public bool AddSkipStudyVote(string playerId)
    {
        lock (_sync)
        {
            if (_phase != GamePhase.CardsReview) return false;
            _skipStudyVotes.Add(playerId);
            int alive = _players.Count(p => p.IsAlive);
            return _skipStudyVotes.Count >= alive && alive > 0;
        }
    }

    public int SkipStudyVotesCount { get { lock (_sync) return _skipStudyVotes.Count; } }

    public bool AddSkipDiscussionVote(string playerId)
    {
        lock (_sync)
        {
            if (_phase != GamePhase.Discussion && _phase != GamePhase.FinalDiscussion && _phase != GamePhase.TieBreakDiscussion)
                return false;
            _skipDiscussionVotes.Add(playerId);
            int alive = _players.Count(p => p.IsAlive);
            return _skipDiscussionVotes.Count >= alive && alive > 0;
        }
    }

    public int SkipDiscussionVotesCount { get { lock (_sync) return _skipDiscussionVotes.Count; } }
    public int AliveCount { get { lock (_sync) return _players.Count(p => p.IsAlive); } }

    // ---------- Карты ----------
    public (Player? Player, CharacterCard? Card) RevealCard(string playerId, string cardType)
    {
        lock (_sync)
        {
            var player = _players.FirstOrDefault(p => p.Id == playerId && p.IsAlive);
            if (player is null) return (null, null);
            var card = player.Cards.FirstOrDefault(c => c.Type == cardType && !c.IsRevealed);
            if (card is null) return (player, null);

            if (_phase == GamePhase.CardsReview)
            {
                if (card.Type != "Суперсила") return (player, null);
            }
            else if (_phase == GamePhase.Speaking)
            {
                if (_activePlayerId != playerId) return (player, null);
                if (_round == 1 && card.Type != "Суперсила") return (player, null);
                if (_revealedThisRound.Contains(playerId)) return (player, null);
                _revealedThisRound.Add(playerId);
            }
            else return (player, null);

            card.IsRevealed = true;
            player.RevealedCount++;
            return (player, card);
        }
    }

    // ---------- Ходы и чат ----------
    public bool CanWriteChat(string playerId)
    {
        lock (_sync)
        {
            if (_phase == GamePhase.Speaking)
            {
                if (_activePlayerId != playerId) return false;
                return _revealedThisRound.Contains(playerId);
            }
            if (_phase == GamePhase.FinalVoting) return false;
            if (_phase == GamePhase.Countdown) return false;
            return true;
        }
    }

    public string? NextActivePlayer()
    {
        lock (_sync)
        {
            var alive = _players.Where(p => p.IsAlive).ToList();
            if (alive.Count == 0) return null;
            int idx = alive.FindIndex(p => p.Id == _activePlayerId);
            if (idx < 0) idx = 0;
            _activePlayerId = alive[(idx + 1) % alive.Count].Id;
            _secondsLeft = 0;
            _speakingTimerActive = false;
            _revealedThisRound.Clear();
            return _activePlayerId;
        }
    }

    public bool SkipTurn(string playerId)
    {
        lock (_sync)
        {
            if (_phase != GamePhase.Speaking) return false;
            if (_activePlayerId != playerId) return false;
            // Скипнуть ход можно только после открытия карты
            return _revealedThisRound.Contains(playerId);
        }
    }

    // ---------- Финальное голосование (с ничьей) ----------
    public (string? EliminatedId, List<Player> Players, bool GameOver, List<string>? Winners, List<string>? TieIds, bool TieBreakNeeded)
        Vote(string voterId, string targetId)
    {
        lock (_sync)
        {
            if (_phase != GamePhase.FinalVoting)
                return (null, _players.ToList(), false, null, null, false);

            var voter = _players.FirstOrDefault(p => p.Id == voterId && p.IsAlive);
            var target = _players.FirstOrDefault(p => p.Id == targetId && p.IsAlive);
            if (voter is null || target is null || voterId == targetId)
                return (null, _players.ToList(), false, null, null, false);

            _votes[voterId] = targetId;
            int alive = _players.Count(p => p.IsAlive);
            if (_votes.Count < alive)
                return (null, _players.ToList(), false, null, null, false);

            var groups = _votes.Values.GroupBy(x => x).OrderByDescending(g => g.Count()).ToList();
            int max = groups[0].Count();
            var top = groups.Where(g => g.Count() == max).Select(g => g.Key).ToList();

            if (top.Count > 1)
            {
                _votes.Clear();
                return (null, _players.ToList(), false, null, top, true);
            }

            string eliminatedId = top[0];
            var eliminated = _players.FirstOrDefault(p => p.Id == eliminatedId);
            if (eliminated != null) eliminated.IsAlive = false;
            _votes.Clear();

            var alivePlayers = _players.Where(p => p.IsAlive).ToList();
            _gameOver = true;
            _phase = GamePhase.GameOver;
            _winners.Clear();
            _winners.AddRange(alivePlayers.Select(p => p.Name));
            return (eliminatedId, _players.ToList(), true, _winners.ToList(), null, false);
        }
    }

    public (string EliminatedId, List<Player> Players, List<string> Winners) ResolveTieByRandom(List<string> tieIds)
    {
        lock (_sync)
        {
            var candidates = _players.Where(p => p.IsAlive && tieIds.Contains(p.Id)).ToList();
            if (candidates.Count == 0) candidates = _players.Where(p => p.IsAlive).ToList();
            var chosen = candidates[_rng.Next(candidates.Count)];
            chosen.IsAlive = false;

            _gameOver = true;
            _phase = GamePhase.GameOver;
            _winners.Clear();
            _winners.AddRange(_players.Where(p => p.IsAlive).Select(p => p.Name));

            return (chosen.Id, _players.ToList(), _winners.ToList());
        }
    }

    public int MusicIndex { get { lock (_sync) return _musicIndex; } }

    public int NextMusic()
    {
        lock (_sync)
        {
            _musicIndex = (_musicIndex + 1) % 3;
            return _musicIndex;
        }
    }

    public int TieBreakCount { get { lock (_sync) return _tieBreakCount; } }
    public void IncrementTieBreakCount() { lock (_sync) _tieBreakCount++; }

    // ---------- Раунды и пары ----------
    public int NextRound()
    {
        lock (_sync)
        {
            _round++;
            return _round;
        }
    }

    public void StartCountdownToFinal()
    {
        lock (_sync)
        {
            _phase = GamePhase.Countdown;
            _countdownValue = 5;
            _secondsLeft = 0;
            _countdownToFinal = true;
            _skipDiscussionVotes.Clear();
            _speakingTimerActive = false;
        }
    }

    public void StartNextRoundFlow()
    {
        lock (_sync)
        {
            _phase = GamePhase.Countdown;
            _countdownValue = 5;
            _secondsLeft = 0;
            _revealedThisRound.Clear();
            _speakingTimerActive = false;
        }
    }

    public (string Bunker, string Threat)? NextBunkerPair()
    {
        lock (_sync)
        {
            _bunkerPairIndex++;
            if (_bunkerPairIndex >= CardDatabase.BunkerPairs.Count)
                _bunkerPairIndex = CardDatabase.BunkerPairs.Count - 1;
            return CardDatabase.BunkerPairs[_bunkerPairIndex];
        }
    }

    public int BunkerPairIndex { get { lock (_sync) return _bunkerPairIndex; } }

    // ---------- Удаление ----------
    public List<Player> RemovePlayer(string playerId)
    {
        lock (_sync)
        {
            _players.RemoveAll(p => p.Id == playerId);
            if (_players.Count == 0)
            {
                _gameStarted = false;
                _gameOver = false;
                _winners.Clear();
                _votes.Clear();
                _skipDiscussionVotes.Clear();
                _skipStudyVotes.Clear();
                _revealedThisRound.Clear();
                _leaderId = null;
                _catastrophe = null;
                _round = 0;
                _tieBreakCount = 0;
            _countdownToFinal = false;
                _phase = GamePhase.Lobby;
                _activePlayerId = null;
                _bunkerPairIndex = -1;
                _secondsLeft = 0;
                _countdownValue = 0;
                _speakingTimerActive = false;
            }
            else if (_leaderId == playerId)
            {
                var newLeader = _players.FirstOrDefault();
                if (newLeader != null) { newLeader.IsLeader = true; _leaderId = newLeader.Id; }
            }
            return _players.ToList();
        }
    }

    public List<Player> GetPlayers() { lock (_sync) return _players.ToList(); }
    public Catastrophe? CurrentCatastrophe { get { lock (_sync) return _catastrophe; } }
    public int CurrentRound { get { lock (_sync) return _round; } }
    public int FinalRoundNumber => FinalRound;
    public bool IsGameStarted { get { lock (_sync) return _gameStarted; } }
    public bool IsGameOver { get { lock (_sync) return _gameOver; } }
    public GamePhase Phase { get { lock (_sync) return _phase; } }
    public string? ActivePlayerId { get { lock (_sync) return _activePlayerId; } }
    public int SecondsLeft { get { lock (_sync) return _secondsLeft; } }
    public int CountdownValue { get { lock (_sync) return _countdownValue; } }
    public string? LeaderId { get { lock (_sync) return _leaderId; } }
    public bool SpeakingTimerActive { get { lock (_sync) return _speakingTimerActive; } }
}
