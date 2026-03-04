using System.Security.Claims;
using Gateway.Common;
using Gateway.Helper;
using Gateway.Utils;
using Microsoft.AspNetCore.Mvc;
using SharedData.SharedDTO;
using SharedData.SharedDTO.Incoming;

namespace Gateway.Service;

public interface IMovieGatewayService
{
    Task<ApiMovieGatewayResponse> GetSpecificMovie(int movieId);
    Task<ActionResult<ApiMovieGatewayResponse>> GetAllMovies();
    Task<ActionResult<ApiMovieGatewayResponse>> CreateMovie(IncomingMovie movie);
    Task<ActionResult<ApiMovieGatewayResponse>> GetMoviesByUserId();
}

public class MovieGatewayService : IMovieGatewayService
{
    private readonly Mediator _mediator;
    private readonly ApiClient _client;
    private readonly string _base;
    private readonly IConfigurationSection _endpoints;

    public MovieGatewayService(Mediator mediator, ApiClient client)
    {
        _mediator = mediator;
        _client = client;
        _endpoints = _mediator.Configuration.GetSection("MovieMsEndpoints");
        _base = _endpoints["base"]?.TrimEnd('/') ?? throw new InvalidOperationException("MovieMsEndpoints:base non trovato nella configurazione");
    }

    private string BuildUrl(string endpointKey, Dictionary<string, string>? replacements = null)
    {
        var path = _endpoints[endpointKey]
            ?? throw new InvalidOperationException($"MovieMsEndpoints:{endpointKey} non trovato nella configurazione");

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

    private static ApiMovieGatewayResponse BuildErrorResponse(int statusCode = 500,
        string message = "Something went wrong with the request")
    {
        return new ApiMovieGatewayResponse
        {
            StatusCode = statusCode,
            Message = message
        };
    }

    public async Task<ApiMovieGatewayResponse> GetSpecificMovie(int movieId)
    {
        try
        {
            var url = BuildUrl("getById", new Dictionary<string, string> { { "id", movieId.ToString() } });
            var response = await _client.GetAsync<ApiMovieGatewayResponse>(url, GetAuthHeaders());

            if (response != null)
                return response;

            _mediator.Logger.LogError("Error while executing the request to MovieMS: the response was null");
            return BuildErrorResponse();
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to MovieMS for getting a specific movie");
            return BuildErrorResponse(500, "Internal server error");
        }
    }

    public async Task<ActionResult<ApiMovieGatewayResponse>> GetAllMovies()
    {
        try
        {
            var url = BuildUrl("getAll");
            var response = await _client.GetAsync<ApiMovieGatewayResponse>(url, GetAuthHeaders());

            if (response == null)
            {
                _mediator.Logger.LogError("Error while executing the request to MovieMS: the response was null");
                return BuildErrorResponse();
            }

            return response;
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to MovieMS for getting all movies");
            return BuildErrorResponse(500, "Internal server error");
        }
    }

    public async Task<ActionResult<ApiMovieGatewayResponse>> CreateMovie(IncomingMovie movie)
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
            movie.PublisherId = userId;
            var response = await _client.SendAsync<IncomingMovie, ApiMovieGatewayResponse>(url, movie, GetAuthHeaders());

            if (response == null)
            {
                _mediator.Logger.LogError("Error while executing the request to MovieMS: the response was null");
                return BuildErrorResponse(500, "Internal gateway error");
            }

            return response;
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to MovieMS for creating a movie");
            return BuildErrorResponse(500, "Internal server error");
        }
    }

    public async Task<ActionResult<ApiMovieGatewayResponse>> GetMoviesByUserId()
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
            var response = await _client.GetAsync<ApiMovieGatewayResponse>(url, GetAuthHeaders());

            if (response == null)
            {
                _mediator.Logger.LogError("Error while executing the request to MovieMS: the response was null");
                return BuildErrorResponse(500, "Internal gateway error");
            }

            return response;
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Exception during the call to MovieMS for getting movies by userId");
            return BuildErrorResponse(500, "Internal server error");
        }
    }
}