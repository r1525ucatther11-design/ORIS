namespace DotAndGame.Shared;

public class Player
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool IsAlive { get; set; } = true;
    public bool IsLeader { get; set; }
    public int RevealedCount { get; set; }
    public List<CharacterCard> Cards { get; set; } = new();

    public override string ToString() => Name;
}
