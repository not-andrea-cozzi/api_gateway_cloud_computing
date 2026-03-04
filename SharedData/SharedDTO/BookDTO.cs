namespace SharedData.SharedDTO;

public class BookDto
{
    public int Id { get; set; }
    public string BookName { get; set; } = "";
    public string Description { get; set; } = "";
    public string PublisherUserName { get; set; } = ""; 
    public DateTime PublishDate { get; set; }
}