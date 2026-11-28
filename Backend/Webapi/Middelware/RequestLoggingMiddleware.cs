using System.Diagnostics;
using System.Security.Claims;
using Domain.Entities;
using Infrastructure.SystemLogs.Interfaces;

namespace WebApi.Middleware;

public class RequestLoggingMiddleware(
    RequestDelegate next,
    ILogger<RequestLoggingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "HTTP {Method} {Path} started",
            context.Request.Method,
            context.Request.Path);

        await next(context);

        stopwatch.Stop();

        logger.LogInformation(
            "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms",
            context.Request.Method,
            context.Request.Path,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);

        // Логи системы для админа: изменяющие запросы и ошибки (GET-запросы без ошибок не сохраняем)
        if (context.Request.Method != HttpMethods.Get || context.Response.StatusCode >= 400)
            await SaveSystemLogAsync(context, stopwatch.ElapsedMilliseconds);
    }

    private async Task SaveSystemLogAsync(HttpContext context, long elapsedMs)
    {
        try
        {
            using var scope = context.RequestServices.CreateScope();
            var systemLogRepository = scope.ServiceProvider.GetRequiredService<ISystemLogRepository>();

            await systemLogRepository.CreateAsync(new SystemLog
            {
                Id = Guid.NewGuid(),
                UserId = context.User.FindFirstValue(ClaimTypes.NameIdentifier),
                Method = context.Request.Method,
                Path = context.Request.Path.ToString(),
                StatusCode = context.Response.StatusCode,
                DurationMs = elapsedMs,
                IpAddress = context.Connection.RemoteIpAddress?.ToString(),
                CreatedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            // Ошибка записи лога не должна ломать запрос
            logger.LogError(ex, "Failed to save system log for {Method} {Path}", context.Request.Method, context.Request.Path);
        }
    }
}
