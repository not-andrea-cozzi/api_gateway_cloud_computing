namespace SharedData.Models;

public class Movie
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public int Duration { get; set; } = 0;
    public string? Description { get; set; }
    public int PublisherId { get; set; }
    public DateTime CreatedAt { get; set; }
}