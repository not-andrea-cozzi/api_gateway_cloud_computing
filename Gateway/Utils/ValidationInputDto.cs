using System.Text.RegularExpressions;

namespace Gateway.Utils;

public static partial class ValidationInputDto
{
    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.IgnoreCase)]
    private static partial Regex EmailRegex();

  
    public static bool ValidatePassword(string password)
    {
        return password.Length >= 8 && password.Any(char.IsUpper);
    }

    public static bool ValidateEmail(string email)
    {
        return !string.IsNullOrEmpty(email) && EmailRegex().IsMatch(email);      
    }

    public static bool IsValidReturnUrl(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return false;

        if (url.StartsWith("/") && !url.StartsWith("//") && !url.StartsWith("/\\"))
        {
            return true;
        }

        // 2. Controllo URL assoluto
        if (Uri.TryCreate(url, UriKind.Absolute, out var uri))
        {

            var baseUri = new Uri("http://localhost:5292");
            return uri.Scheme == baseUri.Scheme &&
                   uri.Host == baseUri.Host &&
                   uri.Port == baseUri.Port;
        }

        return false;
    }

}