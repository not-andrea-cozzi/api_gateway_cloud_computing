using System.Security.Claims;
using Gateway.Helper;
using Gateway.Utils;

namespace Gateway.Security;
using SharedData.Models;


public interface IClaimFactory
{
    ClaimsPrincipal? GenerateUserPrincipal(User user, string userIdEncry);
}

public class ClaimFactory : IClaimFactory
{

    private readonly Mediator _mediator;
    private const string AuthType = "Identity.Application";
    public ClaimFactory(Mediator mediator) => _mediator = mediator;


    public ClaimsPrincipal? GenerateUserPrincipal(User user, string userIdEncryp)
    {
        try
        {
            var claims = new List<Claim>()
            {
                new Claim(ClaimTypes.NameIdentifier, userIdEncryp),
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role),
                new Claim("LastUpdate", DateTime.Now.ToString("O")),
            };
            var identity = new ClaimsIdentity(claims, AuthType);
            return new ClaimsPrincipal(identity);
        }
        catch (Exception ex)
        {
            this._mediator.Logger.LogError(ex, ex.Message);
            return null;
        }
    }
    
}