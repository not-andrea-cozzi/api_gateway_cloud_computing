namespace SharedData.SharedDTO;

public class ApiHealthResponse
{
    public string Status { get; set; } = "Healthy";
    public string Component { get; set; } = "Gateway";
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string Version { get; set; } = "1.0.0";
    public string Message { get; set; } = "Service is operating normally";
}