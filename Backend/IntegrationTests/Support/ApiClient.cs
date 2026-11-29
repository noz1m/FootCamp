using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace IntegrationTests.Support;

// Тонкая обёртка над HttpClient: регистрация/вход и чтение ответа { isSuccess, data, statusCode, ... }
public class ApiClient(HttpClient http)
{
    public const string AdminEmail = "nozimqoziev@gmail.com";   // из DefaultUsers (сиды)
    public const string AdminPassword = "Integration@Admin1"; // только для тестовой БД (Seed:AdminPassword в ApiFactory)
    public const string Password = "Pass@123";

    public HttpClient Http { get; } = http;

    public static string UniqueEmail(string prefix) => $"{prefix}{Guid.NewGuid():N}@test.uz";

    public async Task<string> RegisterAndLoginAsync(string prefix, string role = "User")
    {
        var email = UniqueEmail(prefix);
        var register = await Http.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = $"{prefix} user", email, password = Password, phoneNumber = "+998901112233", role
        });
        Assert.Equal(HttpStatusCode.OK, register.StatusCode);
        return await LoginAsync(email, Password);
    }

    public async Task<string> LoginAsync(string email, string password)
    {
        var response = await Http.PostAsJsonAsync("/api/auth/login", new { email, password });
        var json = await ReadAsync(response, HttpStatusCode.OK);
        return json.GetProperty("data").GetProperty("accessToken").GetString()!;
    }

    public Task<string> AdminTokenAsync() => LoginAsync(AdminEmail, AdminPassword);

    public async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string? token = null, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        if (token != null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body != null)
            request.Content = JsonContent.Create(body);
        return await Http.SendAsync(request);
    }

    public async Task<JsonElement> CallAsync(HttpMethod method, string url, string? token = null, object? body = null,
        HttpStatusCode expected = HttpStatusCode.OK)
    {
        var response = await SendAsync(method, url, token, body);
        return await ReadAsync(response, expected);
    }

    public static async Task<JsonElement> ReadAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync();
        Assert.True(response.StatusCode == expected,
            $"{response.RequestMessage?.Method} {response.RequestMessage?.RequestUri} → {(int)response.StatusCode}, expected {(int)expected}. Body: {text}");
        return string.IsNullOrEmpty(text) ? default : JsonDocument.Parse(text).RootElement.Clone();
    }
}

public static class JsonExtensions
{
    public static JsonElement Data(this JsonElement json) => json.GetProperty("data");
    public static string Str(this JsonElement json, string name) => json.GetProperty(name).GetString()!;
    public static Guid Id(this JsonElement json) => json.GetProperty("id").GetGuid();
}
