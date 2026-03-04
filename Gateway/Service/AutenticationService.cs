using System.Security.Claims;
using Gateway.Dto;
using Gateway.Helper;
using Gateway.Security;
using Gateway.Utils;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using SharedData.Models;

namespace Gateway.Service;

public interface IGatewayAuthService 
{
    Task<(bool Success, string Message)> ExecuteLogin(LoginDto loginDto);
    Task<(bool Success, string Message)> ExecuteSignup(SignUpDto signUpDto);
    Task<bool> ExecuteLogout();
}

public class AuthenticationService : IGatewayAuthService
{
    private readonly Mediator _mediator;
    private readonly IClaimFactory _claimFactory;
    private readonly JwtTokenGenerator _tokenGenerator;

    public AuthenticationService(Mediator mediator, IConfiguration config, IClaimFactory  claimFactory)
    {
        _mediator = mediator;
        _claimFactory = claimFactory;
        var secretKey = config["Jwt:Key"] ?? 
                        throw new Exception("Jwt Key cannot be found");
        var issuer = config["Jwt:Issuer"] ?? "Gateway";
        var audience = config["Jwt:Audience"] ?? "Users";

        _tokenGenerator = new JwtTokenGenerator(secretKey, issuer, audience);
    }

    private string BuildPrincipalAndToken(User user)
    {
        var authKey = _mediator.Configuration["Auth:KeyUserId"];
        if (string.IsNullOrEmpty(authKey))
        {
            throw new InvalidOperationException("KeyUserId cannot be found in configuration");
        }

        var userIdEncrypted = Encryption.Encrypt(user.Id.ToString(), authKey);
        var principal = _claimFactory.GenerateUserPrincipal(user, userIdEncrypted);
        if (principal == null)
        {
            _mediator.Logger.LogError("Cannot create principal for user: {UserId}", user.Id);
            return string.Empty;
        }
        _mediator.Logger.LogInformation($"user role: {user.Role.ToString()}");
        return _tokenGenerator.GenerateToken(userIdEncrypted, user.Username, user.Role.ToString());
    }

    public async Task<(bool Success, string Message)> ExecuteLogin(LoginDto loginDto)
    {
        try
        {
            var user = await _mediator.Context.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Email == loginDto.Email);

            if (user == null || !PasswordHasher.VerifyPassword(loginDto.Password, user.Password))
            {
                return (false, "Credentials are not valid");
            }
        
            var token = BuildPrincipalAndToken(user);
        
            if (string.IsNullOrWhiteSpace(token))
            {
                return (false, "Credentials are not valid");
            }
        
            return (true, token);
        }
        catch (Exception e)
        {
            _mediator.Logger.LogError(e, "Unexpected error during login for user email: {Email}", loginDto.Email);
            return (false, "Si è verificato un errore imprevisto durante il login");
        }
    }

    public async Task<(bool Success, string Message)> ExecuteSignup(SignUpDto signUpDto)
{
    if (await _mediator.Context.Users.AnyAsync(x => x.Email == signUpDto.Email))
    {
        return (false, "This email is already taken");
    }

    var hashPassword = PasswordHasher.HashPasswordToString(signUpDto.Password);
    if (string.IsNullOrEmpty(hashPassword))
    {
        _mediator.Logger.LogError("Hashing failed for email: {Email}", signUpDto.Email);
        return (false, "Error while creating the profile");
    }

    var newUser = new User
    {
        Username = signUpDto.Username,
        Email = signUpDto.Email,
        Password = hashPassword,
        Role = "User",
        CreatedAt = DateTime.UtcNow
    };

    try
    {
        _mediator.Context.Users.Add(newUser);
        await _mediator.Context.SaveChangesAsync();
        var token = BuildPrincipalAndToken(newUser);

        if (string.IsNullOrWhiteSpace(token))
        {
            _mediator.Logger.LogError("User created {UserId} but token generation failed", newUser.Id);
            return (true, "Signup completed, but please login manually.");
        }
        return (true, token);
    }
    catch (DbUpdateException ex)
    {
       
        _mediator.Logger.LogError(ex, "Concurrency error or duplicate email for: {Email}", signUpDto.Email);
        return (false, "This email is already taken");
    }
    catch (Exception e)
    {
        _mediator.Logger.LogError(e, "Unexpected error during signup for: {Email}", signUpDto.Email);
        return (false, "An error occurred");
    }
}

    public async Task<bool> ExecuteLogout()
    {
        var httpContext = _mediator.HttpContextAccessor.HttpContext;
        var userIdEncr = httpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userIdEncr))
        {
            _mediator.Logger.LogError("Cannot get the userid encr from claims");
            return false;
        }

        var authKey = _mediator.Configuration["Auth:KeyUserId"];
        if (string.IsNullOrEmpty(authKey))
        {
            throw new InvalidOperationException("KeyUserId cannot be found in configuration");
        }

        var decryptedUserId = Encryption.Decrypt(userIdEncr, authKey);

        if (string.IsNullOrWhiteSpace(decryptedUserId))
        {
            _mediator.Logger.LogError("userid decrypted is null or white space");
            return false;
        }

        if (!int.TryParse(decryptedUserId, out var userId) || userId <= 0)
        {
            _mediator.Logger.LogError("Cannot parse {DecryptedUserId} or it is <= 0", decryptedUserId);
            return false;
        }

        var userExists = await _mediator.Context.Users
            .AsNoTracking()
            .AnyAsync(x => x.Id == userId);

        if (!userExists)
        {
            _mediator.Logger.LogError("Cannot find user with userid {UserId}", userId);
            return false;
        }

        await httpContext!.SignOutAsync();
        return true;
    }
}