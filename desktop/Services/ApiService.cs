using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace PasteFox.Desktop.Services;

public class ApiService
{
    private readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(15) };
    private string _baseUrl = "https://pastefox.com";
    private string _token = "";

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public void Configure(string baseUrl, string desktopToken, string apiKey)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _token = !string.IsNullOrEmpty(desktopToken) ? desktopToken : apiKey;
    }

    public bool IsAuthenticated => !string.IsNullOrEmpty(_token);

    private HttpRequestMessage CreateRequest(HttpMethod method, string path)
    {
        var req = new HttpRequestMessage(method, $"{_baseUrl}/api/v1{path}");
        if (!string.IsNullOrEmpty(_token))
            req.Headers.Add("X-API-Key", _token);
        return req;
    }

    public async Task<JsonNode?> GetAsync(string path)
    {
        using var req = CreateRequest(HttpMethod.Get, path);
        using var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        return JsonNode.Parse(json);
    }

    public async Task<JsonNode?> PostAsync(string path, object body)
    {
        using var req = CreateRequest(HttpMethod.Post, path);
        req.Content = JsonContent.Create(body, options: JsonOpts);
        using var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        return JsonNode.Parse(json);
    }

    public async Task<JsonNode?> PatchAsync(string path, object body)
    {
        using var req = CreateRequest(HttpMethod.Patch, path);
        req.Content = JsonContent.Create(body, options: JsonOpts);
        using var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        return JsonNode.Parse(json);
    }

    public async Task<JsonNode?> DeleteAsync(string path)
    {
        using var req = CreateRequest(HttpMethod.Delete, path);
        using var res = await _http.SendAsync(req);
        var json = await res.Content.ReadAsStringAsync();
        return JsonNode.Parse(json);
    }

    // ── Auth Flow ──

    // Secret returned by /initiate; only this app instance can collect the
    // token with it, even if the browser URL (which carries the code) leaks.
    private string _pollSecret = "";

    public async Task<(bool Success, string Code, string AuthUrl, string Error)> StartDesktopAuth()
    {
        try
        {
            var url = $"{_baseUrl}/api/auth/desktop/initiate";
            var res = await _http.PostAsJsonAsync(url, new { deviceName = "PasteFox Desktop" });
            var json = await res.Content.ReadFromJsonAsync<JsonNode>();
            if (json?["success"]?.GetValue<bool>() == true)
            {
                var code = json["data"]?["code"]?.GetValue<string>() ?? "";
                var authUrl = json["data"]?["authUrl"]?.GetValue<string>() ?? "";
                _pollSecret = json["data"]?["pollSecret"]?.GetValue<string>() ?? "";
                return (true, code, authUrl, "");
            }
            return (false, "", "", json?["error"]?.GetValue<string>() ?? "Server error");
        }
        catch (Exception ex) { return (false, "", "", ex.Message); }
    }

    public async Task<(string Status, string Token, JsonNode? User)> PollDesktopAuth(string code)
    {
        try
        {
            var url = $"{_baseUrl}/api/auth/desktop/poll?code={Uri.EscapeDataString(code)}";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            if (!string.IsNullOrEmpty(_pollSecret))
                req.Headers.Add("X-Desktop-Poll-Secret", _pollSecret);
            using var res = await _http.SendAsync(req);
            var json = await res.Content.ReadFromJsonAsync<JsonNode>();
            var status = json?["data"]?["status"]?.GetValue<string>() ?? "error";
            var token = json?["data"]?["token"]?.GetValue<string>();
            var user = json?["data"]?["user"];
            return (status, token ?? "", user);
        }
        catch { return ("error", "", null); }
    }

    public async Task CancelDesktopAuth(string code)
    {
        try
        {
            await _http.PostAsJsonAsync($"{_baseUrl}/api/auth/desktop/cancel", new { code });
        }
        catch { /* best effort */ }
    }

    // ── Version Check ──

    public async Task<(string Latest, string MinVersion, string DownloadUrl)?> CheckForUpdates()
    {
        try
        {
            var json = await _http.GetFromJsonAsync<JsonNode>($"{_baseUrl}/api/desktop/version");
            return (
                json?["version"]?.GetValue<string>() ?? "0.0.0",
                json?["minVersion"]?.GetValue<string>() ?? "0.0.0",
                json?["downloadUrl"]?.GetValue<string>() ?? ""
            );
        }
        catch { return null; }
    }
}
