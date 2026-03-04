using Gateway.Common;
using Gateway.Helper;
using Microsoft.AspNetCore.Mvc;
using SharedData.SharedDTO;

namespace Gateway.Service;

public interface IHealthGatewayService
{
    ApiHealthResponse GetGatewayHealth();
    Task<ActionResult<ApiHealthResponse>> GetBookMicroserviceHealth();
    Task<ActionResult<ApiHealthResponse>> GetMovieMicroserviceHealth();
}

public class HealthGatewayService : IHealthGatewayService
{
    private readonly Mediator _mediator;
    private readonly ApiClient _client;

    private readonly string _baseBook;
    private readonly IConfigurationSection _endpointsBook;

    private readonly string _baseMovie;
    private readonly IConfigurationSection _endpointsMovie;

    public HealthGatewayService(Mediator mediator, ApiClient client)
    {
        _mediator = mediator;
        _client = client;

        _endpointsBook = _mediator.Configuration.GetSection("BookMsEndpoints");
        _baseBook = _endpointsBook["base"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("BookMsEndpoints:base non trovato nella configurazione");

        _endpointsMovie = _mediator.Configuration.GetSection("MovieMsEndpoints");
        _baseMovie = _endpointsMovie["base"]?.TrimEnd('/')
            ?? throw new InvalidOperationException("MovieMsEndpoints:base non trovato nella configurazione");
    }

    private string BuildUrl(IConfigurationSection endpoints, string baseUrl, string endpointKey)
    {
        var path = endpoints[endpointKey]
            ?? throw new InvalidOperationException($"{endpoints.Key}:{endpointKey} non trovato nella configurazione");

        return baseUrl + path;
    }

    private static ApiHealthResponse BuildErrorResponse(string component, string message = "Microservice non raggiungibile")
    {
        return new ApiHealthResponse
        {
            Status = "Unhealthy",
            Component = component,
            Timestamp = DateTime.UtcNow,
            Message = message
        };
    }

    public ApiHealthResponse GetGatewayHealth()
    {
        return new ApiHealthResponse
        {
            Status = "Healthy",
            Component = "API Gateway",
            Timestamp = DateTime.UtcNow,
            Message = "Gateway is running smoothly"
        };
    }

    public async Task<ActionResult<ApiHealthResponse>> GetBookMicroserviceHealth()
    {
        try
        {
            var url = BuildUrl(_endpointsBook, _baseBook, "health");
            var response = await _client.GetAsync<ApiHealthResponse>(url);

            if (response == null)
            {
                _mediator.Logger.LogError("Book Microservice health check returned null");
                return BuildErrorResponse("Book Microservice");
            }

            return response;
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception during Book Microservice health check");
            return BuildErrorResponse("Book Microservice", $"Errore: {ex.Message}");
        }
    }

    public async Task<ActionResult<ApiHealthResponse>> GetMovieMicroserviceHealth()
    {
        try
        {
            var url = BuildUrl(_endpointsMovie, _baseMovie, "health");
            var response = await _client.GetAsync<ApiHealthResponse>(url);

            if (response == null)
            {
                _mediator.Logger.LogError("Movie Microservice health check returned null");
                return BuildErrorResponse("Movie Microservice");
            }

            return response;
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception during Movie Microservice health check");
            return BuildErrorResponse("Movie Microservice", $"Errore: {ex.Message}");
        }
    }
}