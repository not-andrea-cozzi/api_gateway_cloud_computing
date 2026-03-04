using System.Security.Claims;
using Gateway.Common;
using Gateway.Helper;
using Gateway.Utils;
using Microsoft.AspNetCore.Mvc;
using SharedData.SharedDTO;
using SharedData.SharedDTO.Incoming;

namespace Gateway.Service;

public interface IBookGatewayService
{
    Task<ApiBookGatewayResponse> GetSpecificBook(int bookId);
    Task<ActionResult<ApiBookGatewayResponse>> GetAllBooks();
    Task<ActionResult<ApiBookGatewayResponse>> CreateBook(IncomingBook book);
    Task<ActionResult<ApiBookGatewayResponse>> GetBooksByUserId();
}

public class BookGatewayService : IBookGatewayService
{
    private readonly Mediator _mediator;
    private readonly ApiClient _client;
    private readonly string _base;
    private readonly IConfigurationSection _endpoints;
    
    public BookGatewayService(Mediator mediator, ApiClient client)
    {
        _mediator = mediator;
        _client = client;
        _endpoints = _mediator.Configuration.GetSection("BookMsEndpoints");
        _base = _endpoints["base"]?.TrimEnd('/') ?? throw new InvalidOperationException("BookMsEndpoints:base non trovato nella configurazione");
    }

    private string BuildUrl(string endpointKey, Dictionary<string, string>? replacements = null)
    {
        var path = _endpoints[endpointKey] 
            ?? throw new InvalidOperationException($"BookMsEndpoints:{endpointKey} non trovato nella configurazione");

        if (replacements != null)
            foreach (var (key, value) in replacements)
                path = path.Replace($"{{{key}}}", value);

        return _base + path;
    }

    private int GetUserId()
    {
        var httpContext = _mediator.HttpContextAccessor.HttpContext;
        var userIdEncr = httpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(userIdEncr))
        {
            _mediator.Logger.LogError("Cannot get the encrypted userid from claims");
            return -1;
        }

        var authKey = _mediator.Configuration["Auth:KeyUserId"];
        if (string.IsNullOrEmpty(authKey))
            throw new InvalidOperationException("KeyUserId cannot be found in configuration");

        var decryptedUserId = Encryption.Decrypt(userIdEncr, authKey);

        if (string.IsNullOrWhiteSpace(decryptedUserId))
        {
            _mediator.Logger.LogError("Decrypted userid is null or whitespace");
            return -1;
        }

        if (!int.TryParse(decryptedUserId, out var userId) || userId <= 0)
        {
            _mediator.Logger.LogError("Cannot parse {DecryptedUserId} or it is <= 0", decryptedUserId);
            return -1;
        }

        return userId;
    }
    
    private string GetUserToken()
    {
        var httpContext = _mediator.HttpContextAccessor.HttpContext;
        var header = httpContext?.Request.Headers["Authorization"].ToString();
        
        if (string.IsNullOrEmpty(header) || !header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return string.Empty; 
        
        return header.Substring("Bearer ".Length).Trim();
    }

    private Dictionary<string, string> GetAuthHeaders()
    {
        var headers = new Dictionary<string, string>
        {
            { "Origin", "http://localhost:5126" }
        };

        var token = GetUserToken();
        if (!string.IsNullOrWhiteSpace(token))
            headers.Add("Authorization", $"Bearer {token}");
        
        return headers;
    }

    private static ApiBookGatewayResponse BuildErrorResponse(int statusCode = 500, 
        string message = "Something went wrong with the request")
    {
        return new ApiBookGatewayResponse
        {
            StatusCode = statusCode,
            Message = message
        };
    }
    
    public async Task<ApiBookGatewayResponse> GetSpecificBook(int bookId)
    {
        try
        {
            var url = BuildUrl("getById", new Dictionary<string, string> { { "id", bookId.ToString() } });
            var response = await _client.GetAsync<ApiBookGatewayResponse>(url, GetAuthHeaders());

            if (response != null)
                return response;
            
            _mediator.Logger.LogError("Error while executing the request to BookMS: the response was null");
            return BuildErrorResponse();
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to BooksMS for getting a specific book");
            return BuildErrorResponse(500, "Internal server error");
        }
    }

    public async Task<ActionResult<ApiBookGatewayResponse>> GetAllBooks()
    {
        try
        {
            var url = BuildUrl("getAll");
            var response = await _client.GetAsync<ApiBookGatewayResponse>(url, GetAuthHeaders());
        
            if (response == null)
            {
                _mediator.Logger.LogError("Error while executing the request to BookMS: the response was null");
                return BuildErrorResponse();
            }
            
            return response;
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to BooksMS for getting all books");
            return BuildErrorResponse(500, "Internal server error");
        }
    }
    
    public async Task<ActionResult<ApiBookGatewayResponse>> CreateBook(IncomingBook book)
    {
        try
        {
            var userId = GetUserId();
            if (userId <= 0)
                return BuildErrorResponse(400, "The request is not complete");

            var token = GetUserToken();
            if (string.IsNullOrWhiteSpace(token))
                return BuildErrorResponse(401, "User is not authenticated");
        
            var url = BuildUrl("create");
            book.PublisherId = userId;
            var response = await _client.SendAsync<IncomingBook, ApiBookGatewayResponse>(url, book, GetAuthHeaders());
        
            if (response == null)
            {
                _mediator.Logger.LogError("Error while executing the request to BookMS: the response was null");
                return BuildErrorResponse(500, "Internal gateway error");
            }

            return response;       
        } 
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to BooksMS for creating a book");
            return BuildErrorResponse(500, "Internal server error");
        }
    }

    public async Task<ActionResult<ApiBookGatewayResponse>> GetBooksByUserId()
    {
        try
        {
            var userId = GetUserId();
            if (userId <= 0)
                return BuildErrorResponse(400, "The request is not complete");

            var token = GetUserToken();
            if (string.IsNullOrWhiteSpace(token))
                return BuildErrorResponse(401, "User is not authenticated");
        
            var url = BuildUrl("getByUserId", new Dictionary<string, string> { { "userId", userId.ToString() } });
            var response = await _client.GetAsync<ApiBookGatewayResponse>(url, GetAuthHeaders());
        
            if (response == null)
            {
                _mediator.Logger.LogError("Error while executing the request to BookMS: the response was null");
                return BuildErrorResponse(500, "Internal gateway error");
            }

            return response;        
        } 
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to BooksMS for getting books by userId");
            return BuildErrorResponse(500, "Internal server error");
        }
      
        
    }
}