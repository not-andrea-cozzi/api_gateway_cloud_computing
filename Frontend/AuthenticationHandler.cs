using System.Net.Http.Headers;
using Microsoft.JSInterop;

namespace Frontend;

public class AuthenticationHandler : DelegatingHandler
{
    private readonly IJSRuntime _jsRuntime;

    public AuthenticationHandler(IJSRuntime jsRuntime)
    {
        _jsRuntime = jsRuntime;
        // NON impostare InnerHandler qui!
    }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, 
        CancellationToken cancellationToken)
    {
        try
        {
            var token = await _jsRuntime.InvokeAsync<string>("localStorage.getItem", "authToken");
            
            if (!string.IsNullOrEmpty(token))
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            }
        }
        catch
        {
            // Se c'è un errore nel recupero del token, procedi senza
        }

        return await base.SendAsync(request, cancellationToken);
    }
}