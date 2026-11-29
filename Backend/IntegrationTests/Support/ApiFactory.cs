using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Testcontainers.PostgreSql;

namespace IntegrationTests.Support;

// Поднимает настоящее приложение (все middleware, миграции, сиды) поверх отдельного PostgreSQL в Docker.
// Рабочая база разработчика не используется. Требуется запущенный Docker.
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    static ApiFactory()
    {
        // Mvc.Testing вычисляет корень приложения MSBuild-выражением, которое ломается на апострофе в пути
        // ("main project's"). Явно задаём корень — фабрика проверяет эту настройку раньше сгенерированной.
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "Solution.sln")))
            dir = dir.Parent;
        var contentRoot = Path.Combine(dir?.FullName ?? throw new InvalidOperationException("Solution.sln not found"), "Webapi");

        var assemblyName = typeof(Program).Assembly.GetName().Name!;
        Environment.SetEnvironmentVariable($"ASPNETCORE_TEST_CONTENTROOT_{assemblyName}", contentRoot);
        Environment.SetEnvironmentVariable($"ASPNETCORE_TEST_CONTENTROOT_{assemblyName.ToUpperInvariant()}", contentRoot);
    }

    private readonly PostgreSqlContainer database = new PostgreSqlBuilder("postgres:17.6-alpine")
        .WithDatabase("footcamp_tests")
        .Build();

    public string UploadsRoot { get; } = Path.Combine(Path.GetTempPath(), "footcamp-it", Guid.NewGuid().ToString("N"));

    public async Task InitializeAsync()
    {
        await database.StartAsync();
        _ = Server; // запуск приложения: миграции и сиды выполняются в Program.cs
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await database.DisposeAsync();
        if (Directory.Exists(UploadsRoot))
            Directory.Delete(UploadsRoot, recursive: true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Отдельное окружение: без user-secrets и appsettings.Development.json разработчика
        builder.UseEnvironment("Testing");

        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = database.GetConnectionString(),
            ["ConnectionStrings:Redis"] = "localhost:1", // заведомо недоступен — кеш пропускается
            ["Jwt:Key"] = "integration-tests-signing-key-0123456789-abcdef",
            ["EmailSettings:Enabled"] = "false",
            ["RateLimiting:AuthPermitLimit"] = "10000",
            ["RateLimiting:GlobalPermitLimit"] = "100000",
            ["Storage:Provider"] = "Local",
            ["Storage:LocalRoot"] = UploadsRoot,
            ["Payments:Provider"] = "Sandbox",
            // админ для тестов создаётся сидом с тестовым паролем (настоящий пароль в репозитории не хранится)
            ["Seed:AdminPassword"] = ApiClient.AdminPassword
        };
        foreach (var (key, value) in settings)
            builder.UseSetting(key, value);
    }
}

[CollectionDefinition(Name)]
public class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "api";
}
