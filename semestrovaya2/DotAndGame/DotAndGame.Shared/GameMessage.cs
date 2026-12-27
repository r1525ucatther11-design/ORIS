namespace DotAndGame.Shared;

public class GameMessage
{
    public string Type { get; set; } = string.Empty;

    public string? Name { get; set; }
    public string? Email { get; set; }
    public string? Text { get; set; }
    public string? CardType { get; set; }
    public string? Value { get; set; }
    public string? ImageFile { get; set; }
    public string? PlayerId { get; set; }
    public string? TargetPlayerId { get; set; }
    public string? EliminatedPlayerId { get; set; }
    public string? LeaderId { get; set; }
    public string? LeaderName { get; set; }
    public string? CatastropheId { get; set; }
    public string? CatastropheText { get; set; }
    public string? ActivePlayerId { get; set; }
    public string? BunkerText { get; set; }
    public string? ThreatText { get; set; }
    public int BunkerPairIndex { get; set; }
    public int Round { get; set; }
    public int MusicIndex { get; set; }
    public int SecondsLeft { get; set; }
    public int CountdownValue { get; set; }
    public int SkipVotesCount { get; set; }
    public int TotalPlayers { get; set; }
    public string? Phase { get; set; }

    public List<Player>? Players { get; set; }
    public List<string>? Winners { get; set; }
    public List<Player>? VoteTargets { get; set; }
    public List<string>? TieCandidateIds { get; set; }
    public bool IsTieBreak { get; set; }
}
