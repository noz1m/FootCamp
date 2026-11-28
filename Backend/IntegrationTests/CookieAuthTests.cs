using System.Net;
using System.Net.Http.Json;
using IntegrationTests.Support;
using Microsoft.AspNetCore.Mvc.Testing;

namespace IntegrationTests;

// Веб-клиент: refresh-токен только в httpOnly cookie, JavaScript его не видит
[Collection(ApiCollection.Name)]
public class CookieAuthTests(ApiFactory factory)
{
    // https — иначе Secure-cookie не отправится обратно
    private readonly HttpClient browser = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        HandleCookies = true
    });

    private HttpRequestMessage Post(string url, object? body = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Add("X-Auth-Mode", "cookie");
        if (body != null) request.Content = JsonContent.Create(body);
        return request;
    }

    private async Task<HttpResponseMessage> LoginAsync()
    {
        var api = new ApiClient(browser);
        var email = ApiClient.UniqueEmail("cookie");
        await api.CallAsync(HttpMethod.Post, "/api/auth/register", body: new
        {
            fullName = "Cookie User", email, password = ApiClient.Password, phoneNumber = "+998901112233"
        });
        return await browser.SendAsync(Post("/api/auth/login", new { email, password = ApiClient.Password }));
    }

    [Fact]
    public async Task Login_SetsHttpOnlyCookie_AndHidesRefreshTokenFromBody()
    {
        var response = await LoginAsync();
        var json = await ApiClient.ReadAsync(response, HttpStatusCode.OK);

        Assert.False(string.IsNullOrEmpty(json.Data().Str("accessToken")));
        Assert.Equal(string.Empty, json.Data().Str("refreshToken"));

        var cookie = Assert.Single(response.Headers.GetValues("Set-Cookie"), c => c.StartsWith("fc_refresh="));
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("path=/api/auth", cookie, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Refresh_WorksWithCookieOnly_AndRotates()
    {
        await LoginAsync();

        var first = await ApiClient.ReadAsync(await browser.SendAsync(Post("/api/auth/refresh-token")), HttpStatusCode.OK);
        var second = await ApiClient.ReadAsync(await browser.SendAsync(Post("/api/auth/refresh-token")), HttpStatusCode.OK);

        Assert.NotEqual(first.Data().Str("accessToken"), string.Empty);
        Assert.Equal(string.Empty, second.Data().Str("refreshToken"));
    }

    [Fact]
    public async Task Logout_RevokesTokenOnServer_StolenCookieIsUseless()
    {
        var login = await LoginAsync();
        var stolen = login.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("fc_refresh=")).Split(';')[0];

        await ApiClient.ReadAsync(await browser.SendAsync(Post("/api/auth/logout")), HttpStatusCode.OK);

        // копия cookie, снятая до выхода, больше не работает — токен отозван в БД, а не просто удалён из браузера
        var attacker = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var request = Post("/api/auth/refresh-token");
        request.Headers.Add("Cookie", stolen);
        var refresh = await attacker.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, refresh.StatusCode);
    }

    [Fact]
    public async Task StolenCookie_WorksBeforeLogout_SanityCheck()
    {
        var login = await LoginAsync();
        var cookie = login.Headers.GetValues("Set-Cookie").First(c => c.StartsWith("fc_refresh=")).Split(';')[0];

        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost"), HandleCookies = false });
        var request = Post("/api/auth/refresh-token");
        request.Headers.Add("Cookie", cookie);

        Assert.Equal(HttpStatusCode.OK, (await client.SendAsync(request)).StatusCode);
    }

    [Fact]
    public async Task Refresh_WithoutCookieOrBody_Unauthorized()
    {
        var anonymous = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = new Uri("https://localhost") });

        var response = await anonymous.SendAsync(Post("/api/auth/refresh-token"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
