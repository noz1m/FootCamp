using System.Text;
using System.Threading.RateLimiting;
using Domain.Entities;
using Infrastructure.Data;
using Infrastructure.DI;
using Infrastructure.Seeds;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using WebApi.Middleware;

// Папка для загружаемых файлов (фото стадионов, аватары, отзывы) должна существовать до старта
Directory.CreateDirectory(Path.Combine(Directory.GetCurrentDirectory(), "wwwroot"));

// Тексты API, уведомлений и писем — на английском: числа и даты форматируем независимо от локали сервера
// (иначе на сервере с ru-RU получится "300000,00" и "28 нояб. 2026" внутри английского текста)
System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = System.Globalization.CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// ================= TIME ZONE =================
// Часы работы стадионов и «день» в слотах/статистике — по местному времени платформы (IANA-идентификатор)
var timeZoneId = builder.Configuration["App:TimeZone"] ?? "Asia/Tashkent";
Infrastructure.Helpers.ScheduleHelper.TimeZone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);

// ================= SECRETS =================
// Поддержка DATABASE_URL (Render / Railway) и URI-формата postgres://...
var rawConn = builder.Configuration["ConnectionStrings:DefaultConnection"];
if (string.IsNullOrWhiteSpace(rawConn))
    rawConn = Environment.GetEnvironmentVariable("DATABASE_URL");
if (!string.IsNullOrWhiteSpace(rawConn))
{
    if (rawConn.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
        rawConn.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
    {
        var uri = new Uri(rawConn);
        var userInfo = uri.UserInfo.Split(':', 2);
        var npgsqlBuilder = new Npgsql.NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = uri.Port > 0 ? uri.Port : 5432,
            Database = uri.AbsolutePath.TrimStart('/'),
            Username = Uri.UnescapeDataString(userInfo[0]),
            Password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "",
            SslMode = Npgsql.SslMode.Prefer,
        };
        builder.Configuration["ConnectionStrings:DefaultConnection"] = npgsqlBuilder.ConnectionString;
    }
    else
    {
        builder.Configuration["ConnectionStrings:DefaultConnection"] = rawConn;
    }
}

// Секреты не хранятся в appsettings.json. Локально — user-secrets (dotnet user-secrets set "Jwt:Key" "..."),
// на сервере — переменные окружения (Jwt__Key, ConnectionStrings__DefaultConnection, EmailSettings__Password).
string[] requiredSecrets = ["ConnectionStrings:DefaultConnection", "Jwt:Key"];
var missingSecrets = requiredSecrets.Where(k => string.IsNullOrWhiteSpace(builder.Configuration[k])).ToList();
if (missingSecrets.Count > 0)
    throw new InvalidOperationException(
        $"Missing configuration: {string.Join(", ", missingSecrets)}. " +
        "Set them with 'dotnet user-secrets set <key> <value>' (Webapi project) or environment variables.");

if (Encoding.UTF8.GetByteCount(builder.Configuration["Jwt:Key"]!) < 32)
    throw new InvalidOperationException("Jwt:Key must be at least 32 bytes long.");

// ================= HTTP CONTEXT =================
builder.Services.AddHttpContextAccessor();

// ================= CONTROLLERS =================
builder.Services.AddControllers();

// ================= SWAGGER (NSwag) =================
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApiDocument(options =>
{
    options.Title = "FootCamp API";
    options.Version = "v1";
    options.Description = "FootCamp Backend API";

    options.AddSecurity("Bearer", new NSwag.OpenApiSecurityScheme
    {
        Type = NSwag.OpenApiSecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = NSwag.OpenApiSecurityApiKeyLocation.Header,
        Description = "Введите JWT токен"
    });

    options.OperationProcessors.Add(
        new NSwag.Generation.Processors.Security.AspNetCoreOperationSecurityScopeProcessor("Bearer"));
});

// ================= INFRASTRUCTURE =================
builder.Services.AddInfrastructure(builder.Configuration);

// ================= IDENTITY =================
builder.Services
    .AddIdentity<ApplicationUser, IdentityRole>()
    .AddEntityFrameworkStores<DataContext>()
    .AddDefaultTokenProviders();

// ================= JWT AUTH =================
// AddIdentity() делает cookie-схему схемой по умолчанию — явно переключаем аутентификацию и challenge на JWT,
// иначе Bearer-токены игнорируются и [Authorize] возвращает 401 с редиректом на /Account/Login
builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        options.DefaultForbidScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(options =>
    {
        var key = Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!);
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(key),
            ClockSkew = TimeSpan.Zero,
        };

        // WebSocket (SignalR) не умеет слать заголовок Authorization — токен приходит в ?access_token=
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];
                if (!string.IsNullOrEmpty(token) && context.HttpContext.Request.Path.StartsWithSegments("/hubs"))
                    context.Token = token;
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// ================= SIGNALR (чат встреч в реальном времени) =================
builder.Services.AddSignalR();
builder.Services.AddSingleton<Infrastructure.MeetingChats.Interfaces.IMeetingChatNotifier, WebApi.Hubs.SignalRMeetingChatNotifier>();

// ================= CORS =================
// Cors:AllowedOrigins — домены фронтенда (https://stadiumhub.uz и т.д.).
// Пустой список: в Development разрешены все источники, в остальных окружениях — ни один.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()?
    .Where(o => !string.IsNullOrWhiteSpace(o)).ToArray() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length > 0)
            policy.WithOrigins(allowedOrigins).AllowAnyMethod().AllowAnyHeader().AllowCredentials();
        else if (builder.Environment.IsDevelopment())
            policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader();
        // иначе политика пустая — кросс-доменные запросы из браузера запрещены
    });
});

// ================= RATE LIMITING =================
var globalPermitLimit = builder.Configuration.GetValue("RateLimiting:GlobalPermitLimit", 100);
var authPermitLimit = builder.Configuration.GetValue("RateLimiting:AuthPermitLimit", 10);

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Общий лимит запросов в минуту с одного IP (по умолчанию 100)
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = globalPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));

    // Строгий лимит для авторизации — защита от перебора паролей (по умолчанию 10 в минуту)
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = authPermitLimit,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// CVE-2026-70159 (DoS в SignalR) исправлена в ASP.NET Core 10.0.13 — серверная часть SignalR берётся из рантайма
if (Environment.Version < new Version(10, 0, 13))
    app.Logger.LogWarning("ASP.NET Core runtime {Version} is affected by CVE-2026-70159 (SignalR DoS). Update the runtime to 10.0.13 or later.",
        Environment.Version);

if (!app.Environment.IsDevelopment() && allowedOrigins.Length == 0)
    app.Logger.LogWarning("Cors:AllowedOrigins is empty — browsers on other domains cannot call the API.");

// Песочница платежей подтверждает оплату со слов клиента — допустимо только при разработке
if (!app.Environment.IsDevelopment() &&
    app.Services.GetRequiredService<Infrastructure.PaymentGateway.IPaymentGateway>().IsSandbox)
    app.Logger.LogWarning("Payments use the SANDBOX gateway: clients can mark payments as paid. Configure a real gateway for production.");

// ================= AUTO MIGRATION + SEED =================
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<DataContext>();
    await context.Database.MigrateAsync();

    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    await DefaultRoles.SeedRolesAsync(roleManager);

    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
    await DefaultUsers.SeedUsersAsync(userManager, app.Configuration, app.Logger);

    await DefaultSportTypes.SeedSportTypesAsync(context);
}

// ================= PIPELINE =================
if (app.Environment.IsDevelopment())
{
    app.UseOpenApi();
    app.UseSwaggerUi();
}

// За reverse proxy (nginx): реальный IP клиента и схема — из X-Forwarded-*.
// Без этого все пользователи видны с IP прокси и делят один лимит запросов.
// ReverseProxy:Enabled включать, только если API недоступен напрямую из интернета (иначе заголовки можно подделать).
if (app.Configuration.GetValue("ReverseProxy:Enabled", false))
{
    var forwarded = new ForwardedHeadersOptions
    {
        ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor |
                           Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
        ForwardLimit = 1
    };
    forwarded.KnownIPNetworks.Clear();
    forwarded.KnownProxies.Clear();
    app.UseForwardedHeaders(forwarded);
}

// Редирект на HTTPS — только если у приложения есть HTTPS-эндпоинт. На профиле http и за nginx (TLS на прокси)
// порта нет: middleware ничего не делает и лишь пишет предупреждение «Failed to determine the https port».
var urls = app.Configuration["ASPNETCORE_URLS"] ?? app.Configuration["urls"] ?? string.Empty;
if (urls.Contains("https://", StringComparison.OrdinalIgnoreCase) ||
    !string.IsNullOrEmpty(app.Configuration["HTTPS_PORT"] ?? app.Configuration["ASPNETCORE_HTTPS_PORT"]))
{
    app.UseHttpsRedirection();
}
app.UseStaticFiles(); // раздача загруженных фото (/uploads/...)
app.UseCors("Frontend");
app.UseRateLimiter();

// ================= MIDDLEWARE =================
app.UseMiddleware<ErrorHandlingMiddleware>();
app.UseMiddleware<RequestLoggingMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.UseMiddleware<UserActivityMiddleware>();

app.MapControllers();
app.MapHub<WebApi.Hubs.MeetingChatHub>("/hubs/meeting-chat");

app.Run();
// Точка входа доступна интеграционным тестам (WebApplicationFactory<Program>)
public partial class Program;
