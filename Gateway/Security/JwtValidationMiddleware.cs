using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Gateway.Dto;
using Microsoft.IdentityModel.Tokens;

public class JwtValidationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;

    public JwtValidationMiddleware(RequestDelegate next, string secretKey, string issuer, string audience)
    {
        _next = next;
        _secretKey = secretKey;
        _issuer = issuer;
        _audience = audience;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var authHeader = context.Request.Headers["Authorization"].FirstOrDefault();

        if (string.IsNullOrEmpty(authHeader) || !authHeader.StartsWith("Bearer "))
        {
            await ReturnCustomUnauthorized(context, "Token mancante o formato non valido.");
            return; // Interrompe la catena qui
        }

        var token = authHeader.Split(" ").Last();

        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_secretKey);

            var principal = tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _issuer,
                ValidateAudience = true,
                ValidAudience = _audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);


            context.User = principal;
            await _next(context); 
        }
        catch (SecurityTokenExpiredException)
        {
            await ReturnCustomUnauthorized(context, "Il token è scaduto.");
        }
        catch (Exception)
        {
            await ReturnCustomUnauthorized(context, "Token non valido o corrotto.");
        }
    }

    private static async Task ReturnCustomUnauthorized(HttpContext context, string message)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        context.Response.ContentType = "application/json";

        var response = new ApiAuthResponse
        {
            StatusCode = (ushort)StatusCodes.Status401Unauthorized,
            Message = message,
            AccessToken = string.Empty,
            RedirectUrl = "/login" 
        };
        
        await context.Response.WriteAsJsonAsync(response);
    }
}