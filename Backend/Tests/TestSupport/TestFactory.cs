using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Microsoft.AspNetCore.Http;

namespace Tests.TestSupport;

public static class TestFactory
{
    private static readonly Lazy<IMapper> LazyMapper = new(() =>
    {
        var config = MappingConfig.CreateConfig();
        config.Compile();
        return new Mapper(config);
    });

    // Настоящий маппер с профилем проекта — тесты заодно проверяют, что маппинги не падают
    public static IMapper Mapper => LazyMapper.Value;

    // IHttpContextAccessor с авторизованным пользователем (или анонимным, если userId == null)
    public static IHttpContextAccessor HttpContextFor(string? userId, params string[] roles)
    {
        var claims = new List<Claim>();
        if (userId != null)
            claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

        var identity = new ClaimsIdentity(claims, userId == null ? null : "Test");
        var context = new DefaultHttpContext { User = new ClaimsPrincipal(identity) };
        return new HttpContextAccessor { HttpContext = context };
    }
}
