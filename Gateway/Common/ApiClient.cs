using System.Text.Json;
using Polly;
using Polly.Registry;

namespace Gateway.Common;

public class ApiClient
{
    private readonly HttpClient _client;
    private readonly ResiliencePipeline _pipeline;
    private static readonly JsonSerializerOptions _options = new() { PropertyNameCaseInsensitive = true };

    public ApiClient(HttpClient client, ResiliencePipelineProvider<string> pipelineProvider)
    {
        _client = client;
        _pipeline = pipelineProvider.GetPipeline("api-resilience");
    }

    #region Metodi Protetti (Con Resilienza/Polly)

    public async Task<TResponse?> GetResilientAsync<TResponse>(string url, IDictionary<string, string>? headers = null, CancellationToken ct = default)
    {
        return await _pipeline.ExecuteAsync(async token => 
            await SendInternalAsync<object, TResponse>(HttpMethod.Get, url, null, headers, token), ct);
    }

    public async Task<TResponse?> SendResilientAsync<TRequest, TResponse>(string url, TRequest body, IDictionary<string, string>? headers = null, CancellationToken ct = default)
    {
        return await _pipeline.ExecuteAsync(async token => 
            await SendInternalAsync<TRequest, TResponse>(HttpMethod.Post, url, body, headers, token), ct);
    }

    #endregion

    #region Metodi Non Protetti (Chiamata Diretta)

    public async Task<TResponse?> GetAsync<TResponse>(string url, IDictionary<string, string>? headers = null, CancellationToken ct = default)
    {
        return await SendInternalAsync<object, TResponse>(HttpMethod.Get, url, null, headers, ct);
    }

    public async Task<TResponse?> SendAsync<TRequest, TResponse>(string url, TRequest body, IDictionary<string, string>? headers = null, CancellationToken ct = default)
    {
        return await SendInternalAsync<TRequest, TResponse>(HttpMethod.Post, url, body, headers, ct);
    }

    #endregion

    private async Task<TResponse?> SendInternalAsync<TRequest, TResponse>(
        HttpMethod method, 
        string url, 
        TRequest? body, 
        IDictionary<string, string>? headers, 
        CancellationToken ct)
    {
        using var request = new HttpRequestMessage(method, url);
        
        if (body != null)
            request.Content = JsonContent.Create(body, options: _options);

        ApplyHeaders(request, headers);

        using var response = await _client.SendAsync(request, ct);
        
        response.EnsureSuccessStatusCode();

        return await response.Content.ReadFromJsonAsync<TResponse>(_options, ct);
    }

    private static void ApplyHeaders(HttpRequestMessage request, IDictionary<string, string>? headers)
    {
        if (headers == null) return;
        foreach (var header in headers)
        {
            if (!request.Headers.TryAddWithoutValidation(header.Key, header.Value))
                request.Content?.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }
    }
}