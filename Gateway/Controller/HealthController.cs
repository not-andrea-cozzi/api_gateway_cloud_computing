using Gateway.Common;
using Gateway.Helper;
using Gateway.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedData.SharedDTO;

namespace Gateway.Controller;

[ApiController]
[Route("api/health")]
public class HealthController : ControllerBase
{
    private readonly Mediator _mediator;
    private readonly IHealthGatewayService _healthService;

    public HealthController(Mediator mediator, IHealthGatewayService bookservice)
    {
        _mediator = mediator;
        _healthService = bookservice;
    }

    [Authorize(Roles =  "Admin")]
    [HttpGet("gateway")]
    public ActionResult<ApiHealthResponse> GetGatewayHealth()
    {
        this._mediator.Logger.LogInformation("Gateway Health Request");
        var response = new ApiHealthResponse
        {
            Status = "Healthy",
            Component = "API Gateway",
            Timestamp = DateTime.UtcNow,
            Message = "Gateway is running smoothly"
        };

        return Ok(response);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("microservices")]
    public async Task<ActionResult<List<ApiHealthResponse>>> GetMsHealth()
    {
        var bookTask  = _healthService.GetBookMicroserviceHealth();
        var movieTask = _healthService.GetMovieMicroserviceHealth();

        await Task.WhenAll(bookTask, movieTask);

        var results = new List<ApiHealthResponse>();
        results.Add((await bookTask).Value!);
        results.Add((await movieTask).Value!);

        var allHealthy = results.All(r => r.Status == "Healthy");

        return allHealthy
            ? Ok(results)
            : StatusCode(503, results);
    }
}