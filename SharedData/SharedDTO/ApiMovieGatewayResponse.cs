namespace SharedData.SharedDTO;

public class ApiMovieGatewayResponse
{
    public int StatusCode { get; set; }
    public string Message { get; set; }
    public IEnumerable<object> Data { get; set; }
    public int DataLength { get; set; }
    public string? DataType { get; set; }

    public static ApiMovieGatewayResponse BadRequest(string message = "Invalid request") => new()
    {
        StatusCode = 400,
        Message = message,
        Data = [],
        DataLength = 0,
        DataType = null
    };

    public static ApiMovieGatewayResponse InternalError(string message = "An internal server error occurred") => new()
    {
        StatusCode = 500,
        Message = message,
        Data = [],
        DataLength = 0,
        DataType = null
    };

    public static ApiMovieGatewayResponse Ok(IEnumerable<object> data, string? dataType = null) => new()
    {
        StatusCode = 200,
        Message = "Success",
        Data = data,
        DataLength = data.Count(),
        DataType = dataType
    };

    public static ApiMovieGatewayResponse NoContent(string message = "") => new()
    {
        StatusCode = 204,
        Message = message,
        Data = Enumerable.Empty<object>(),
        DataLength = 0,
        DataType = null
    };
}