namespace DotAndGame.Shared;

public class CharacterCard
{
    public string Type { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Strengths { get; set; } = string.Empty;
    public string Weaknesses { get; set; } = string.Empty;
    public string ImageFile { get; set; } = string.Empty;
    public bool IsRevealed { get; set; }
}
