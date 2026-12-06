using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MedCare.MVC.Models;

namespace MedCare.MVC.Services;

public sealed class MedCareApiClient(HttpClient http, IHttpContextAccessor accessor)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };
    private HttpRequestMessage Request(HttpMethod method, string url)
    {
        var request = new HttpRequestMessage(method, url);
        var token = accessor.HttpContext?.Session.GetString("AccessToken");
        if (!string.IsNullOrWhiteSpace(token)) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
    public async Task<T?> GetAsync<T>(string url, CancellationToken ct = default)
    {
        using var req = Request(HttpMethod.Get, url); using var res = await http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new ApiUnauthorizedException();
        if (!res.IsSuccessStatusCode) return default;
        return await res.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }
    public async Task<T?> SendAsync<T>(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        using var req = Request(method, url); if (body is not null) req.Content = JsonContent.Create(body, options: JsonOptions);
        using var res = await http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new ApiUnauthorizedException();
        if (!res.IsSuccessStatusCode)
        {
            var message = await res.Content.ReadAsStringAsync(ct);
            throw new ApiRequestException((int)res.StatusCode, ExtractMessage(message));
        }
        if (res.Content.Headers.ContentLength == 0) return default;
        return await res.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }
    public async Task<T?> GetOrThrowAsync<T>(string url, CancellationToken ct = default)
    {
        using var req = Request(HttpMethod.Get, url); using var res = await http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new ApiUnauthorizedException();
        if (res.StatusCode == System.Net.HttpStatusCode.Forbidden) throw new ApiRequestException(403, "لا تملك صلاحية الوصول إلى هذه البيانات.");
        if (res.StatusCode == System.Net.HttpStatusCode.NotFound) return default;
        if (!res.IsSuccessStatusCode) throw new ApiRequestException((int)res.StatusCode, ExtractMessage(await res.Content.ReadAsStringAsync(ct)));
        return await res.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
    }
    public async Task SendNoContentAsync(HttpMethod method, string url, object? body = null, CancellationToken ct = default)
    {
        using var req = Request(method, url); if (body is not null) req.Content = JsonContent.Create(body, options: JsonOptions);
        using var res = await http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new ApiUnauthorizedException();
        if (res.StatusCode == System.Net.HttpStatusCode.Forbidden) throw new ApiRequestException(403, "لا تملك صلاحية تنفيذ هذه العملية.");
        if (!res.IsSuccessStatusCode) throw new ApiRequestException((int)res.StatusCode, ExtractMessage(await res.Content.ReadAsStringAsync(ct)));
    }
    public async Task<(byte[] Bytes, string ContentType)?> DownloadAsync(string url, CancellationToken ct = default)
    {
        using var req = Request(HttpMethod.Get, url); using var res = await http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new ApiUnauthorizedException();
        if (!res.IsSuccessStatusCode) return null;
        return (await res.Content.ReadAsByteArrayAsync(ct), res.Content.Headers.ContentType?.ToString() ?? "application/octet-stream");
    }
    public async Task UploadFileAsync(string url, IFormFile file, string? description, CancellationToken ct = default)
    {
        using var req = Request(HttpMethod.Post, url);
        using var form = new MultipartFormDataContent();
        await using var stream = file.OpenReadStream();
        using var fileContent = new StreamContent(stream);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType);
        form.Add(fileContent, "file", file.FileName);
        if (!string.IsNullOrWhiteSpace(description)) form.Add(new StringContent(description), "description");
        req.Content = form;
        using var res = await http.SendAsync(req, ct);
        if (res.StatusCode == System.Net.HttpStatusCode.Unauthorized) throw new ApiUnauthorizedException();
        if (res.StatusCode == System.Net.HttpStatusCode.Forbidden) throw new ApiRequestException(403, "لا تملك صلاحية رفع المرفقات.");
        if (!res.IsSuccessStatusCode) throw new ApiRequestException((int)res.StatusCode, ExtractMessage(await res.Content.ReadAsStringAsync(ct)));
    }
    public async Task<LoginResponse?> LoginAsync(LoginRequest model, CancellationToken ct = default)
    {
        using var res = await http.PostAsJsonAsync("api/auth/login", model, JsonOptions, ct);
        if (!res.IsSuccessStatusCode) return null;
        return await res.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions, ct);
    }
    private static string ExtractMessage(string raw)
    {
        try
        {
            using var doc = JsonDocument.Parse(raw);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String) return m.GetString() ?? raw;
                if (doc.RootElement.TryGetProperty("errors", out var errs) && errs.ValueKind == JsonValueKind.Object)
                {
                    var list = new List<string>();
                    foreach (var prop in errs.EnumerateObject())
                        if (prop.Value.ValueKind == JsonValueKind.Array) foreach (var e in prop.Value.EnumerateArray()) if (e.ValueKind == JsonValueKind.String) list.Add(e.GetString() ?? "");
                    if (list.Count > 0) return string.Join(" | ", list);
                }
                if (doc.RootElement.TryGetProperty("title", out var t) && t.ValueKind == JsonValueKind.String) return t.GetString() ?? raw;
            }
        }
        catch { }
        return string.IsNullOrWhiteSpace(raw) ? "تعذر تنفيذ الطلب." : raw;
    }
}
public sealed class ApiUnauthorizedException : Exception { }
public sealed class ApiRequestException(int statusCode, string message) : Exception(message) { public int StatusCode { get; } = statusCode; }
