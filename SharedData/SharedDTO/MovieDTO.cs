namespace SharedData.SharedDTO;

public class MovieDto
{
    public int Id { get; set; }
    public string MovieName { get; set; } = "";
    public int Duration { get; set; }
    public string? Description { get; set; }
    public string PublisherUserName { get; set; } = "";
    public DateTime PublishDate { get; set; }
}