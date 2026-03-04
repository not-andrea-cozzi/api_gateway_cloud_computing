using Gateway.Helper;
using Gateway.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedData.SharedDTO;
using SharedData.SharedDTO.Incoming;

namespace Gateway.Controller;

[ApiController]
[Authorize]
[Route("api/movie")]
public class MovieGatewayController : ControllerBase
{
    private readonly Mediator _mediator;
    private readonly IMovieGatewayService _movieGatewayService;

    public MovieGatewayController(Mediator mediator, IMovieGatewayService movieGatewayService)
    {
        _mediator = mediator;
        _movieGatewayService = movieGatewayService;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiMovieGatewayResponse>> GetMovie([FromRoute] int id)
    {
        try
        {
            if (id <= 0)
                return BadRequest(ApiMovieGatewayResponse.BadRequest("Invalid movie ID provided"));

            return await _movieGatewayService.GetSpecificMovie(id);
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in GetMovie endpoint");
            return StatusCode(500, ApiMovieGatewayResponse.InternalError());
        }
    }

    [HttpGet("getall")]
    public async Task<ActionResult<ApiMovieGatewayResponse>> GetAllMovies()
    {
        try
        {
            return await _movieGatewayService.GetAllMovies();
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in GetAllMovies endpoint");
            return StatusCode(500, ApiMovieGatewayResponse.InternalError());
        }
    }

    [HttpGet("user")]
    public async Task<ActionResult<ApiMovieGatewayResponse>> GetMoviesByUserId()
    {
        try
        {
            return await _movieGatewayService.GetMoviesByUserId();
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in GetMoviesByUserId endpoint");
            return StatusCode(500, ApiMovieGatewayResponse.InternalError());
        }
    }

    [HttpPost("create")]
    public async Task<ActionResult<ApiMovieGatewayResponse>> CreateMovie([FromBody] IncomingMovie movieDto)
    {
        try
        {
            return await _movieGatewayService.CreateMovie(movieDto);
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in CreateMovie endpoint");
            return StatusCode(500, ApiMovieGatewayResponse.InternalError());
        }
    }
}