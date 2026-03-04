using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Gateway.Dto;
using Gateway.Helper;
using Gateway.Service;
using Gateway.Utils;

namespace Gateway.Controller;

[ApiController]
[Route("api/authentication")]
public class AuthenticationController : ControllerBase
{
    private readonly IGatewayAuthService _authService;
    private readonly Mediator _mediator; 

    public AuthenticationController(IGatewayAuthService authService, Mediator mediator)
    {
        _authService = authService;
        _mediator = mediator;
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseBase>> Login([FromBody] LoginDto loginDto, [FromQuery] string? next)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return Ok(new ApiAuthResponse 
            { 
                StatusCode = 200, 
                Message = "Already logged in", 
                RedirectUrl = "/dashboard" 
            });
        }
        
        if (!ValidationInputDto.ValidateEmail(loginDto.Email) || !ValidationInputDto.ValidatePassword(loginDto.Password))
        {
            return Ok(new ApiResponseBase { StatusCode = 400, Message = "Params are not valid" });
        }

        var isNextValid = !string.IsNullOrWhiteSpace(next) && Uri.IsWellFormedUriString(next, UriKind.RelativeOrAbsolute);
            
        var (success, resultMessage) = await _authService.ExecuteLogin(loginDto);
        
        if (!success)
        {
            return Ok(new ApiResponseBase { StatusCode = 400, Message = resultMessage });
        }

        return Ok(new ApiAuthResponse 
        { 
            StatusCode = 200, 
            Message = "Login Success", 
            AccessToken = resultMessage, 
            RedirectUrl = isNextValid ? next : null 
        });
    }
    
    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponseBase>> Register([FromBody] SignUpDto signUpDto)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return Ok(new ApiAuthResponse 
            { 
                StatusCode = 200, 
                Message = "Already logged in", 
                RedirectUrl = "/dashboard" 
            });
        }
        
        if (!ValidationInputDto.ValidateEmail(signUpDto.Email) || !ValidationInputDto.ValidatePassword(signUpDto.Password))
        {
            return Ok(new ApiResponseBase { StatusCode = 400, Message = "Params are not valid" });
        }

        var (success, resultMessage) = await _authService.ExecuteSignup(signUpDto);
        
        if (!success)
        {
            return Ok(new ApiResponseBase { StatusCode = 400, Message = resultMessage });
        }

        return Ok(new ApiAuthResponse 
        { 
            StatusCode = 200, 
            Message = "Registration Success", 
            AccessToken = resultMessage 
        });
    }

    [HttpPost("logout")]
    [Authorize]
    public async Task<ActionResult<ApiResponseBase>> Logout()
    {
        try
        {
            var isLoggedOut = await _authService.ExecuteLogout();
            
            return isLoggedOut ? Ok(new ApiResponseBase { StatusCode = 204, Message = string.Empty })
                : Ok(new ApiResponseBase { StatusCode = 400, Message = "Cannot logout the user" });
        }
        catch (Exception ex)
        {
            _mediator.Logger.LogError(ex, "Error during logout process");
            return Ok(new ApiResponseBase { StatusCode = 500, Message = "An unexpected error occurred" });
        }
    }
}