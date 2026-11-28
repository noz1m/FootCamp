using System.Net;
using System.Net.Http.Json;
using IntegrationTests.Support;

namespace IntegrationTests;

[Collection(ApiCollection.Name)]
public class AuthAndAccessTests(ApiFactory factory)
{
    private readonly ApiClient api = new(factory.CreateClient());

    [Fact]
    public async Task Register_Login_Me_Refresh()
    {
        var email = ApiClient.UniqueEmail("auth");
        await api.CallAsync(HttpMethod.Post, "/api/auth/register", body: new
        {
            fullName = "Auth Tester", email, password = ApiClient.Password, phoneNumber = "+998901112233"
        });

        var login = await api.CallAsync(HttpMethod.Post, "/api/auth/login", body: new { email, password = ApiClient.Password });
        var access = login.Data().Str("accessToken");
        var refresh = login.Data().Str("refreshToken");

        var me = await api.CallAsync(HttpMethod.Get, "/api/users/me", access);
        Assert.Equal(email, me.Data().Str("email"));

        var refreshed = await api.CallAsync(HttpMethod.Post, "/api/auth/refresh-token", body: new { accessToken = access, refreshToken = refresh });
        Assert.NotEqual(refresh, refreshed.Data().Str("refreshToken"));

        // старый refresh-токен после ротации больше не действует
        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/auth/refresh-token", null,
            new { accessToken = access, refreshToken = refresh }, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WrongPassword_Unauthorized()
    {
        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/auth/login", null,
            new { email = ApiClient.AdminEmail, password = "wrong-password" }, HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_InvalidInput_IsValidated()
    {
        var response = await api.Http.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "X", email = "not-an-email", password = "123", phoneNumber = "+998901112233"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("/api/admin/users")]
    [InlineData("/api/admin/statistics")]
    [InlineData("/api/bookings")]
    [InlineData("/api/payments")]
    public async Task AdminEndpoints_Anonymous401_User403_Admin200(string url)
    {
        await Scenario.ExpectAsync(api, HttpMethod.Get, url, null, null, HttpStatusCode.Unauthorized);

        var user = await api.RegisterAndLoginAsync("plain");
        await Scenario.ExpectAsync(api, HttpMethod.Get, url, user, null, HttpStatusCode.Forbidden);

        await Scenario.ExpectAsync(api, HttpMethod.Get, url, await api.AdminTokenAsync(), null, HttpStatusCode.OK);
    }

    [Fact]
    public async Task BlockedUser_CannotLogIn()
    {
        var email = ApiClient.UniqueEmail("blocked");
        await api.CallAsync(HttpMethod.Post, "/api/auth/register", body: new
        {
            fullName = "To Block", email, password = ApiClient.Password, phoneNumber = "+998901112233"
        });
        var token = await api.LoginAsync(email, ApiClient.Password);
        var userId = (await api.CallAsync(HttpMethod.Get, "/api/users/me", token)).Data().Str("id");

        await api.CallAsync(HttpMethod.Put, $"/api/admin/users/{userId}/block", await api.AdminTokenAsync());

        await Scenario.ExpectAsync(api, HttpMethod.Post, "/api/auth/login", null,
            new { email, password = ApiClient.Password }, HttpStatusCode.Forbidden);
    }
}
