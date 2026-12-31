namespace Hydra.Kernel.Api;

public interface IApiClient
{
    /// <summary>Send a request with per-request headers or form content. The caller disposes the response.</summary>
    Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken = default);

    void SetBaseAddress(string baseUrl);
    Task<TResponse?> GetAsync<TResponse>(
        string url,
        CancellationToken cancellationToken = default);

    Task<TResponse?> PostAsync<TRequest, TResponse>(
        string url,
        TRequest request,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Same as PostAsync but does not throw on non-success status codes;
    /// the response body is deserialized regardless (useful for APIs that return error details in a 4xx body).
    /// </summary>
    Task<(System.Net.HttpStatusCode StatusCode, TResponse? Body, string RawBody)> PostWithErrorBodyAsync<TRequest, TResponse>(
        string url,
        TRequest request,
        CancellationToken cancellationToken = default);

    Task<TResponse?> PutAsync<TRequest, TResponse>(
        string url,
        TRequest request,
        CancellationToken cancellationToken = default);

    Task DeleteAsync(
        string url,
        CancellationToken cancellationToken = default);

    Task<TResponse?> DeleteAsync<TResponse>(
        string url,
        CancellationToken cancellationToken = default);
}