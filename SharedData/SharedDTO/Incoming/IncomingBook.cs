namespace SharedData.SharedDTO.Incoming;

public class IncomingBook
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public int PublisherId { get; set; } = 0;
}

public class IncomingMovie
{
    public string Name { get; set; } = "";
    public int Duration { get; set; } = 0;
    public string Description { get; set; } = "";
    public int PublisherId { get; set; } = 0;
}