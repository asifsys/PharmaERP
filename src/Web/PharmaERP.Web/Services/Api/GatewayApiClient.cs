
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;

namespace PharmaERP.Web.Services.Api;

public sealed class GatewayApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public GatewayApiClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<T?> GetAsync<T>(string endpoint, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(
            HttpMethod.Get, endpoint, null, cancellationToken);
    }

    public Task<T?> PostAsync<T>(string endpoint, object request, CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(
            HttpMethod.Post, endpoint, request, cancellationToken);
    }

    public Task<T?> PutAsync<T>(string endpoint, object request,  CancellationToken cancellationToken = default)
    {
        return SendAsync<T>(HttpMethod.Put, endpoint, request, cancellationToken);
    }

    public async Task DeleteAsync(string endpoint, CancellationToken cancellationToken = default)
    {
        using var response = await SendRequestAsync(HttpMethod.Delete, endpoint, null, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);
    }

    private async Task<T?> SendAsync<T>(HttpMethod method, string endpoint, object? request, CancellationToken cancellationToken)
    {
        using var response = await SendRequestAsync(method, endpoint, request, cancellationToken);

        await EnsureSuccessAsync(response, cancellationToken);

        if (response.StatusCode == HttpStatusCode.NoContent)
            return default;

        return await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendRequestAsync(HttpMethod method, string endpoint, object? request, CancellationToken cancellationToken)
    {
        using var message = new HttpRequestMessage(method, endpoint);

        if (request is not null)
            message.Content = JsonContent.Create(request, options: JsonOptions);

        // Forward the signed-in user's access token when using
        // ASP.NET Core OpenID Connect with tokens saved in the auth session.
        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext is not null)
        {
            var accessToken =
                await httpContext.GetTokenAsync("access_token");

            if (!string.IsNullOrWhiteSpace(accessToken))
            {
                message.Headers.Authorization =
                    new AuthenticationHeaderValue("Bearer", accessToken);
            }
        }

        return await _httpClient.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        throw new HttpRequestException(
            $"API request failed. HTTP {(int)response.StatusCode} " +
            $"{response.ReasonPhrase}. Response: {responseBody}",
            null,
            response.StatusCode);
    }
}
