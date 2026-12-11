using System.Net.Http.Json;
using System.Text.Json;

namespace AgriConnect.Hosting;

// Services exchange DTOs over HTTP; they never open another service's database.
public class PeerClient
{
    private readonly IHttpClientFactory _clients;
    private readonly IConfiguration _config;
    private static readonly Dictionary<string, int> Ports = new()
    {
        { "farmer", 5128 },
        { "supplier", 5022 },
        { "officer", 5029 },
        { "admin", 5038 },
    };

    public PeerClient(IHttpClientFactory clients, IConfiguration config)
    {
        _clients = clients;
        _config = config;
    }

    public Uri Base(string service) =>
        new(_config[$"Services:{service}"] ?? $"http://127.0.0.1:{Ports[service]}/");

    public Task<T> GetAsync<T>(string service, string path) => SendAsync<T>(service, path, null, HttpMethod.Get);

    public async Task<T> TryGetAsync<T>(string service, string path, T fallback)
    {
        try
        {
            return await GetAsync<T>(service, path);
        }
        catch (HttpRequestException)
        {
            return fallback;
        }
        catch (TaskCanceledException)
        {
            return fallback;
        }
    }

    public Task<T> PostAsync<T>(string service, string path, object body) =>
        SendAsync<T>(service, path, body, HttpMethod.Post);

    public Task<T> PutAsync<T>(string service, string path, object body) =>
        SendAsync<T>(service, path, body, HttpMethod.Put);

    private async Task<T> SendAsync<T>(string service, string path, object? body, HttpMethod? method = null)
    {
        using var request = new HttpRequestMessage(
            method ?? (body == null ? HttpMethod.Get : HttpMethod.Post),
            new Uri(Base(service), "internal/" + path)
        );
        request.Headers.Add("X-Agri-Peer", _config["PeerKey"]);
        if (body != null)
            request.Content = JsonContent.Create(body);
        using var response = await _clients.CreateClient("services").SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            string message = $"{service} service cannot complete this operation.";
            try
            {
                var error = await response.Content.ReadFromJsonAsync<JsonElement>();
                if (error.TryGetProperty("message", out var m))
                    message = m.GetString() ?? message;
            }
            catch (JsonException) { }
            throw new Problem(
                (int)response.StatusCode >= 500 ? 503 : (int)response.StatusCode,
                message
            );
        }
        if (response.StatusCode == System.Net.HttpStatusCode.NoContent || response.Content.Headers.ContentLength == 0)
        {
            return default!;
        }
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }
}
