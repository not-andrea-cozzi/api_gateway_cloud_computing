using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SharedData.Context;
using SharedData.Models;
using SharedData.SharedDTO;
using SharedData.SharedDTO.Incoming;

[ApiController]
[Route("api/book")]
public class BookController : ControllerBase
{
    private readonly SharedDbContext _context;

    public BookController(SharedDbContext context)
    {
        _context = context;
    }
    
    private static (bool IsValid, string? ErrorMessage)  ValidateIncomingBook(IncomingBook? book)
    {
        if (book == null)
            return (false, "Il corpo della richiesta non può essere vuoto.");

        if (string.IsNullOrWhiteSpace(book.Name))
            return (false, "Il nome del libro è obbligatorio.");

        if (book.Name.Length > 200)
            return (false, "Il nome del libro non può superare i 200 caratteri.");

        if (book.Description?.Length > 1000)
            return (false, "La descrizione non può superare i 1000 caratteri.");

        if (book.PublisherId <= 0)
            return (false, "PublisherId deve essere un valore positivo.");

        return (true, null);
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetBookById(int id)
    {
        try
        {
            var book = await (from b in _context.Books
                join u in _context.Users on b.PublisherId equals u.Id
                where b.Id == id
                select new BookDto
                {
                    Id = b.Id,
                    BookName = b.Name,
                    Description = b.Description,
                    PublisherUserName = u.Username,
                    PublishDate = b.CreatedAt
                }).FirstOrDefaultAsync();

            if (book == null)
                return NotFound(ApiBookGatewayResponse.BadRequest("Libro non trovato."));

            return Ok(ApiBookGatewayResponse.Ok(new List<BookDto> { book }, typeof(BookDto).Name));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiBookGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpGet("user/{userId}")]
    public async Task<IActionResult> GetBooksByUserId(int userId)
    {
        try
        {
            var books = await (from b in _context.Books
                join u in _context.Users on b.PublisherId equals u.Id
                where b.PublisherId == userId
                select new BookDto
                {
                    Id = b.Id,
                    BookName = b.Name,
                    Description = b.Description,
                    PublisherUserName = u.Username,
                    PublishDate = b.CreatedAt
                }).ToListAsync();

            return Ok(ApiBookGatewayResponse.Ok(books, typeof(BookDto).Name));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiBookGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpGet("getall")]
    public async Task<ActionResult<ApiBookGatewayResponse>> GetAllBooks()
    {
        try
        {
            var books = await (from b in _context.Books
                join u in _context.Users on b.PublisherId equals u.Id
                select new BookDto
                {
                    Id = b.Id,
                    BookName = b.Name,
                    Description = b.Description,
                    PublisherUserName = u.Username,
                    PublishDate = b.CreatedAt
                }).ToListAsync();

            return Ok(ApiBookGatewayResponse.Ok(books, typeof(BookDto).Name));
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiBookGatewayResponse.InternalError(ex.Message));
        }
    }

    [HttpPost("create")]
    public async Task<IActionResult> CreateBook([FromBody] IncomingBook newBook)
    {
        var (isValid, errorMessage)  = ValidateIncomingBook(newBook);
        if (!isValid)
            return BadRequest(ApiBookGatewayResponse.BadRequest(errorMessage!));

        try
        {
            var book = new Book()
            {
                CreatedAt = DateTime.UtcNow,
                Name = newBook.Name,
                Description = newBook.Description,
                PublisherId = newBook.PublisherId,
            };

            _context.Books.Add(book);
            await _context.SaveChangesAsync();

            return Ok(ApiBookGatewayResponse.NoContent());
        }
        catch (Exception ex)
        {
            return StatusCode(500, ApiBookGatewayResponse.InternalError(ex.Message));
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
                    Component = "Book Microservice",
                    Timestamp = DateTime.UtcNow,
                    Message = "Database non raggiungibile"
                });
            }

            return Ok(new ApiHealthResponse
            {
                Status = "Healthy",
                Component = "Book Microservice",
                Timestamp = DateTime.UtcNow,
                Message = "Microservice e database operativi"
            });
        }
        catch (Exception ex)
        {
            return StatusCode(503, new ApiHealthResponse
            {
                Status = "Unhealthy",
                Component = "Book Microservice",
                Timestamp = DateTime.UtcNow,
                Message = $"Errore: {ex.Message}"
            });
        }
    }
}