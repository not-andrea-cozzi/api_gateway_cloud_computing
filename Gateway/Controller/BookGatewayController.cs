using Gateway.Helper;
using Gateway.Service;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SharedData.SharedDTO;
using SharedData.SharedDTO.Incoming;

namespace Gateway.Controller;

[ApiController]
[Authorize]
[Route("api/book")]
public class BookGatewayController : ControllerBase
{
    private readonly Mediator _mediator;
    private readonly IBookGatewayService _bookGatewayService;

    public BookGatewayController(Mediator mediator, IBookGatewayService bookGatewayService)
    {
        _mediator = mediator;
        _bookGatewayService = bookGatewayService;
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiBookGatewayResponse>> GetBook([FromRoute] int id)
    {
        try
        {
            if (id <= 0)
                return BadRequest(ApiBookGatewayResponse.BadRequest("Invalid book ID provided"));

            return await _bookGatewayService.GetSpecificBook(id);
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in GetBook endpoint");
            return StatusCode(500, ApiBookGatewayResponse.InternalError());
        }
    }

    [HttpGet("getall")]
    public async Task<ActionResult<ApiBookGatewayResponse>> GetAllBooks()
    {
        try
        {
            return await _bookGatewayService.GetAllBooks();
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in GetAllBooks endpoint");
            return StatusCode(500, ApiBookGatewayResponse.InternalError());
        }
    }

    [HttpGet("user")]
    public async Task<ActionResult<ApiBookGatewayResponse>> GetBooksByUserId()
    {
        try
        {
            return await _bookGatewayService.GetBooksByUserId();
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in GetBooksByUserId endpoint");
            return StatusCode(500, ApiBookGatewayResponse.InternalError());
        }
    }

    [HttpPost("create")]
    public async Task<ActionResult<ApiBookGatewayResponse>> CreateBook([FromBody] IncomingBook bookDto)
    {
        try
        {
            return await _bookGatewayService.CreateBook(bookDto);
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Exception caught in CreateBook endpoint");
            return StatusCode(500, ApiBookGatewayResponse.InternalError());
        }
    }
    
}