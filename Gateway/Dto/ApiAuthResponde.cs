namespace Gateway.Dto;


public class ApiResponseBase
{
    public UInt16 StatusCode { get; set; }
    public string Message { get; set; } = "";
}
public class ApiAuthResponse : ApiResponseBase
{
    public string AccessToken { get; set; } = "";  
    public string? RedirectUrl { get; set; }
}
