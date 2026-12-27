using DotAndGame.Shared;

namespace DotAndGame.Server;

public class GameState
{
    private readonly object _sync = new();

    private readonly List<Player> _players = new();
    private readonly List<GamePoint> _points = new();
    private readonly string[] _palette = new[]
    {
        "#E74C3C", "#3498DB", "#2ECC71", "#9B59B6", "#F39C12", "#1ABC9C"
    };

    public (Player Player, List<Player> Players, List<GamePoint> Points) AddPlayer(string name)
    {
        lock (_sync)
        {
            if (_players.Count >= _palette.Length)
                throw new InvalidOperationException("Нет свободных цветов.");

            var player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Name = name,
                Color = _palette[_players.Count]
            };
            _players.Add(player);

            return (player, _players.ToList(), _points.ToList());
        }
    }

    public List<Player> RemovePlayer(string playerId)
    {
        lock (_sync)
        {
            _players.RemoveAll(p => p.Id == playerId);

            if (_players.Count == 0)
            {
                _points.Clear();
            }

            return _players.ToList();
        }
    }

    public GamePoint AddPoint(string playerId, float x, float y)
    {
        lock (_sync)
        {
            var player = _players.FirstOrDefault(p => p.Id == playerId);
            var color = player?.Color ?? string.Empty;

            var point = new GamePoint
            {
                X = x,
                Y = y,
                PlayerId = playerId,
                Color = color
            };
            _points.Add(point);
            return point;
        }
    }

    public List<GamePoint> GetPoints()
    {
        lock (_sync) return _points.ToList();
    }

    public List<Player> GetPlayers()
    {
        lock (_sync) return _players.ToList();
    }
}
