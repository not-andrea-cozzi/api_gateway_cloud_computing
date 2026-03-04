using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedData.Context;
using SharedData.Models;
using SharedData.SharedDTO;
using SharedData.SharedDTO.Incoming;

[ApiController]
[Route("api/movie")]
public class MovieController : ControllerBase
{
    private readonly SharedDbContext _context;

    public MovieController(SharedDbContext context)
    {
        _context = context;
    }

    private static (bool IsValid, string? ErrorMessage) ValidateIncomingMovie(IncomingMovie? movie)
    {
        if (movie == null)
            return (false, "The request body cannot be empty.");

        if (string.IsNullOrWhiteSpace(movie.Name))
            return (false, "The movie name is required.");

        if (movie.Name.Length > 200)
            return (false, "The movie name cannot exceed 200 characters.");

        if (movie.Description?.Length > 1000)
            return (false, "The description cannot exceed 1000 characters.");

        if (movie.PublisherId <= 0)
            return (false, "PublisherId must be a positive value.");

        return (true, null);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetMovieById(int id)
    {
        try
        {
            var movie = await (from m in _context.Movies
                join u in _context.Users on m.PublisherId equals u.Id
                where m.Id == id
                select new MovieDto
                {
                    Id = m.Id,
                    MovieName = m.Name,
                    Description = m.Description,
                    PublisherUserName = u.Username,
                    PublishDate = m.CreatedAt
                }).FirstOrDefaultAsync();

            if (movie == null)
                return NotFound(ApiMovieGatewayResponse.BadRequest("Movie not found."));

            return Ok(ApiMovieGatewayResponse.Ok(new List<MovieDto> { movie }, typeof(MovieDto).Name));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiMovieGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetMoviesByUserId(int userId)
    {
        try
        {
            var movies = await (from m in _context.Movies
                join u in _context.Users on m.PublisherId equals u.Id
                where m.PublisherId == userId
                select new MovieDto
                {
                    Id = m.Id,
                    MovieName = m.Name,
                    Description = m.Description,
                    PublisherUserName = u.Username,
                    PublishDate = m.CreatedAt
                }).ToListAsync();

            return Ok(ApiMovieGatewayResponse.Ok(movies, typeof(MovieDto).Name));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiMovieGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpGet("getall")]
    public async Task<ActionResult<ApiMovieGatewayResponse>> GetAllMovies()
    {
        try
        {
            var movies = await (from m in _context.Movies
                join u in _context.Users on m.PublisherId equals u.Id
                select new MovieDto
                {
                    Id = m.Id,
                    MovieName = m.Name,
                    Description = m.Description,
                    PublisherUserName = u.Username,
                    PublishDate = m.CreatedAt
                }).ToListAsync();

            return Ok(ApiMovieGatewayResponse.Ok(movies, typeof(MovieDto).Name));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiMovieGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateMovie([FromBody] IncomingMovie newMovie)
    {
        var (isValid, errorMessage) = ValidateIncomingMovie(newMovie);
        if (!isValid)
            return BadRequest(ApiMovieGatewayResponse.BadRequest(errorMessage!));

        try
        {
            var movie = new Movie()
            {
                CreatedAt = DateTime.UtcNow,
                Name = newMovie.Name,
                Description = newMovie.Description,
                PublisherId = newMovie.PublisherId,
            };

            _context.Movies.Add(movie);
            await _context.SaveChangesAsync();

            return Ok(ApiMovieGatewayResponse.NoContent());
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiMovieGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpGet("health")]
    public async Task<IActionResult> GetHealth()
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync();

            if (!canConnect)
            {
                return StatusCode(503, new ApiHealthResponse
                {
                    Status = "Unhealthy",
                    Component = "Movie Microservice",
                    Timestamp = DateTime.UtcNow,
                    Message = "Database unreachable"
                });
            }

            return Ok(new ApiHealthResponse
            {
                Status = "Healthy",
                Component = "Movie Microservice",
                Timestamp = DateTime.UtcNow,
                Message = "Microservice and database operational"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new ApiHealthResponse
            {
                Status = "Unhealthy",
                Component = "Movie Microservice",
                Timestamp = DateTime.UtcNow,
                Message = $"Error: {ex.Message}"
            });
        }
    }
}