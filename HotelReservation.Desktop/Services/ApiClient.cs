using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace HotelReservation.Desktop.Services;

public sealed class ApiClient(HttpClient httpClient, IAuthSession session, INavigationService navigation) : IApiClient
{
    private static readonly JsonSerializerOptions JsonOptions = CreateJsonOptions();

    public Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
        => SendAsync<T>(HttpMethod.Get, path, null, cancellationToken);

    public Task<TResponse> PostAsync<TRequest, TResponse>(string path, TRequest body, CancellationToken cancellationToken = default)
        => SendAsync<TResponse>(HttpMethod.Post, path, body, cancellationToken);

    public async Task PostAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default)
        => _ = await SendAsync<JsonElement?>(HttpMethod.Post, path, body, cancellationToken);

    public async Task PostAsync(string path, CancellationToken cancellationToken = default)
        => _ = await SendAsync<JsonElement?>(HttpMethod.Post, path, null, cancellationToken);

    public async Task PutAsync<TRequest>(string path, TRequest body, CancellationToken cancellationToken = default)
        => _ = await SendAsync<JsonElement?>(HttpMethod.Put, path, body, cancellationToken);

    public async Task DeleteAsync(string path, CancellationToken cancellationToken = default)
        => _ = await SendAsync<JsonElement?>(HttpMethod.Delete, path, null, cancellationToken);

    public async Task<byte[]> GetBytesAsync(string path, CancellationToken cancellationToken = default)
    {
        using var request = CreateRequest(HttpMethod.Get, path, null);
        using var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadAsByteArrayAsync(cancellationToken);
    }

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = CreateRequest(method, path, body);
        using var response = await httpClient.SendAsync(request, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
            return default!;
        var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, cancellationToken);
        return result!;
    }

    private HttpRequestMessage CreateRequest(HttpMethod method, string path, object? body)
    {
        var request = new HttpRequestMessage(method, path);
        if (body is not null)
            request.Content = JsonContent.Create(body, options: JsonOptions);
        if (!string.IsNullOrWhiteSpace(session.Token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.Token);
        return request;
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode) return;
        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        string? title = null;
        string? detail = null;
        try
        {
            using var json = JsonDocument.Parse(body);
            if (json.RootElement.TryGetProperty("title", out var titleProperty)) title = titleProperty.GetString();
            if (json.RootElement.TryGetProperty("detail", out var detailProperty)) detail = detailProperty.GetString();
            if (detail is null && json.RootElement.TryGetProperty("message", out var messageProperty)) detail = messageProperty.GetString();
        }
        catch (JsonException) { detail = string.IsNullOrWhiteSpace(body) ? null : body; }

        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            var hadSession = session.IsAuthenticated;
            session.Clear();
            if (hadSession) navigation.ShowLogin();
        }
        var message = response.StatusCode switch
        {
            HttpStatusCode.Unauthorized => "Votre session a expiré. Veuillez vous reconnecter.",
            HttpStatusCode.Forbidden => "Votre compte n'est pas autorisé à effectuer cette action.",
            _ => title ?? $"L’API a retourné le statut {(int)response.StatusCode}."
        };
        throw new ApiException(response.StatusCode, message, detail);
    }

    private static JsonSerializerOptions CreateJsonOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }
}
