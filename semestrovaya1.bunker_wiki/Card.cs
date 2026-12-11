[Table("cards")]
public class Card
{
    [Column("id", true)]
    public int Id { get; set; }
    
    [Column("title")]
    public string Title { get; set; } = "";
    
    [Column("category")]
    public string Category { get; set; } = "";
    
    [Column("description")]
    public string Description { get; set; } = "";
}

public class User
{
    public int Id { get; set; }
    public string Login { get; set; } = "";
    public string Role { get; set; } = "admin";
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}

public class Review
{
    public int Id { get; set; }
    public int CardId { get; set; }
    public string AuthorName { get; set; } = "";
    public string Text { get; set; } = "";
    public int Rating { get; set; }
}