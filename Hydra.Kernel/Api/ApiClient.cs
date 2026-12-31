using System.Net.Http.Json;
using System.Text.Json;

namespace Hydra.Kernel.Api;

public class ApiClient : IApiClient
{
    private readonly HttpClient _httpClient;

    // Preserve the status and error body for APIs with provider-specific failures.
    public Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken = default) =>
        _httpClient.SendAsync(request, cancellationToken);

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = false
    };

    /// <summary>
    /// 
    /// </summary>
    /// <param name="httpClient"></param>
    public ApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="baseUrl"></param>
    public void SetBaseAddress(string baseUrl)
    {
        _httpClient.BaseAddress = new Uri(baseUrl);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="TResponse"></typeparam>
    /// <param name="url"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<TResponse?> GetAsync<TResponse>(
        string url,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.GetAsync(
            url,
            cancellationToken);

        return await ReadResponse<TResponse>(
            response,
            cancellationToken);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="TRequest"></typeparam>
    /// <typeparam name="TResponse"></typeparam>
    /// <param name="url"></param>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<TResponse?> PostAsync<TRequest, TResponse>(
        string url,
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            url,
            request,
            JsonOptions,
            cancellationToken);

        Console.WriteLine("[response)] " + response);

        return await ReadResponse<TResponse>(
            response,
            cancellationToken);
    }

    /// <summary>
    /// Posts JSON and deserializes the body even when the status code is not successful.
    /// </summary>
    public async Task<(System.Net.HttpStatusCode StatusCode, TResponse? Body, string RawBody)> PostWithErrorBodyAsync<TRequest, TResponse>(
        string url,
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PostAsJsonAsync(
            url,
            request,
            JsonOptions,
            cancellationToken);

        var raw = await response.Content.ReadAsStringAsync(cancellationToken);

        TResponse? body = default;
        if (!string.IsNullOrWhiteSpace(raw))
        {
            try
            {
                body = JsonSerializer.Deserialize<TResponse>(raw, JsonOptions);
            }
            catch (JsonException)
            {
                // body is not the expected JSON (e.g. HTML error page); caller can inspect RawBody
            }
        }

        return (response.StatusCode, body, raw);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="TRequest"></typeparam>
    /// <typeparam name="TResponse"></typeparam>
    /// <param name="url"></param>
    /// <param name="request"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<TResponse?> PutAsync<TRequest, TResponse>(
        string url,
        TRequest request,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.PutAsJsonAsync(
            url,
            request,
            JsonOptions,
            cancellationToken);

        return await ReadResponse<TResponse>(
            response,
            cancellationToken);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <param name="url"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task DeleteAsync(
        string url,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(
            url,
            cancellationToken);

        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="TResponse"></typeparam>
    /// <param name="url"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    public async Task<TResponse?> DeleteAsync<TResponse>(
        string url,
        CancellationToken cancellationToken = default)
    {
        using var response = await _httpClient.DeleteAsync(
            url,
            cancellationToken);

        return await ReadResponse<TResponse>(
            response,
            cancellationToken);
    }

    /// <summary>
    /// 
    /// </summary>
    /// <typeparam name="TResponse"></typeparam>
    /// <param name="response"></param>
    /// <param name="cancellationToken"></param>
    /// <returns></returns>
    private static async Task<TResponse?> ReadResponse<TResponse>(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        response.EnsureSuccessStatusCode();

        if (response.Content.Headers.ContentLength == 0)
            return default;

        return await response.Content.ReadFromJsonAsync<TResponse>(
            JsonOptions,
            cancellationToken);
    }
}