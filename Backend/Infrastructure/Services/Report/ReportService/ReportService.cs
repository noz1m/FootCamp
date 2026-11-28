using Domain.Pagination;
using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.ReportDTOs;
using Domain.Entities;
using Domain.Filter;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.Reports.Interfaces;
using Infrastructure.Reviews.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Users.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Reports.Services;

public class ReportService(
    IReportRepository reportRepository,
    IReviewRepository reviewRepository,
    IStadiumRepository stadiumRepository,
    IUserRepository userRepository,
    UserManager<ApplicationUser> userManager,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<ReportService> logger,
    IMapper mapper) : IReportService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<PagedResponse<GetReportDTOs>> GetReportsAsync(ReportFilter filter)
    {
        try
        {
            var result = await reportRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetReportDTOs>>(result.Data ?? []);
            return PagedResponse<GetReportDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Reports retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting reports");
            return PagedResponse<GetReportDTOs>.Fail("Failed to retrieve reports.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReportDTOs>> GetReportByIdAsync(Guid id)
    {
        try
        {
            var report = await reportRepository.GetByIdAsync(id);
            if (report == null)
                return Response<GetReportDTOs>.Fail("Report not found.", HttpStatusCode.NotFound);

            var dto = mapper.Map<GetReportDTOs>(report);
            return Response<GetReportDTOs>.Success(dto, "Report retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting report with id: {Id}", id);
            return Response<GetReportDTOs>.Fail("Failed to retrieve report.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetReportDTOs>> GetMyReportsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetReportDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var result = await reportRepository.GetAllAsync(new ReportFilter { ReporterId = userId, PageNumber = page.PageNumber, PageSize = page.PageSize });
            var dto = mapper.Map<List<GetReportDTOs>>(result.Data ?? []);
            return PagedResponse<GetReportDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, "Your reports retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user reports");
            return PagedResponse<GetReportDTOs>.Fail("Failed to retrieve reports.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReportDTOs>> CreateReportAsync(CreateReportDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetReportDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var entityType = dto.EntityType.ToLower();

            // Проверяем что объект жалобы существует и определяем его автора
            var targetUserId = await GetTargetUserIdAsync(entityType, dto.EntityId);
            if (targetUserId == null)
                return Response<GetReportDTOs>.Fail($"Reported {entityType} not found.", HttpStatusCode.NotFound);

            if (targetUserId == userId)
                return Response<GetReportDTOs>.Fail("You cannot report your own content.", HttpStatusCode.BadRequest);

            var hasPending = await reportRepository.HasPendingReportAsync(userId, entityType, dto.EntityId);
            if (hasPending)
                return Response<GetReportDTOs>.Fail("You have already reported this content.", HttpStatusCode.Conflict);

            var report = mapper.Map<Report>(dto);
            report.Id = Guid.NewGuid();
            report.ReporterId = userId;
            report.EntityType = entityType;
            report.Reason = dto.Reason.ToLower();
            report.Status = "pending";
            report.CreatedAt = DateTime.UtcNow;

            await reportRepository.CreateAsync(report);

            var result = await reportRepository.GetByIdAsync(report.Id);
            var resultDto = mapper.Map<GetReportDTOs>(result!); // запись только что создана
            return Response<GetReportDTOs>.Created(resultDto, "Report submitted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating report");
            return Response<GetReportDTOs>.Fail("Failed to submit report.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReportDTOs>> ResolveReportAsync(Guid id, ResolveReportDTOs dto)
    {
        try
        {
            var adminId = GetCurrentUserId();
            if (string.IsNullOrEmpty(adminId))
                return Response<GetReportDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var report = await reportRepository.GetByIdAsync(id);
            if (report == null)
                return Response<GetReportDTOs>.Fail("Report not found.", HttpStatusCode.NotFound);

            if (report.Status != "pending")
                return Response<GetReportDTOs>.Fail("Report has already been processed.", HttpStatusCode.BadRequest);

            switch (dto.Action)
            {
                case "delete_content":
                    var deleteResult = await DeleteContentAsync(report.EntityType, report.EntityId);
                    if (deleteResult != null)
                        return Response<GetReportDTOs>.Fail(deleteResult, HttpStatusCode.BadRequest);
                    report.Status = "resolved";
                    break;

                case "block_user":
                    var targetUserId = await GetTargetUserIdAsync(report.EntityType, report.EntityId);
                    if (targetUserId == null)
                        return Response<GetReportDTOs>.Fail("Content author not found.", HttpStatusCode.NotFound);

                    await BlockUserAsync(targetUserId);
                    report.Status = "resolved";
                    break;

                default: // reject
                    report.Status = "rejected";
                    break;
            }

            report.AdminResponse = dto.AdminResponse;
            report.ResolvedById = adminId;
            report.ResolvedAt = DateTime.UtcNow;
            report.Reporter = null!; // не обновляем связанного пользователя
            await reportRepository.UpdateAsync(report);

            await notificationService.NotifyAsync(report.ReporterId, "report_status",
                "Report status changed",
                $"Your report on {report.EntityType} has been {report.Status}." +
                (string.IsNullOrEmpty(dto.AdminResponse) ? string.Empty : $" Admin response: {dto.AdminResponse}"));

            var result = await reportRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetReportDTOs>(result);
            return Response<GetReportDTOs>.Success(resultDto, $"Report {report.Status} successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while resolving report with id: {Id}", id);
            return Response<GetReportDTOs>.Fail("Failed to resolve report.", HttpStatusCode.InternalServerError);
        }
    }

    // Возвращает ID автора контента (или самого пользователя), null — если объект не найден
    private async Task<string?> GetTargetUserIdAsync(string entityType, string entityId)
    {
        switch (entityType)
        {
            case "review":
                if (!Guid.TryParse(entityId, out var reviewId)) return null;
                var review = await reviewRepository.GetByIdAsync(reviewId);
                return review?.UserId;

            case "stadium":
                if (!Guid.TryParse(entityId, out var stadiumId)) return null;
                var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
                return stadium?.OwnerId;

            case "user":
                var user = await userRepository.GetByIdAsync(entityId);
                return user?.Id;

            default:
                return null;
        }
    }

    // Возвращает текст ошибки или null при успехе
    private async Task<string?> DeleteContentAsync(string entityType, string entityId)
    {
        switch (entityType)
        {
            case "review":
                var review = await reviewRepository.GetByIdAsync(Guid.Parse(entityId));
                if (review == null) return "Review not found.";

                await reviewRepository.DeleteAsync(review);
                await cache.RemoveAsync(CacheKeys.StadiumReviews(review.StadiumId));
                await cache.RemoveAsync(CacheKeys.StadiumRating(review.StadiumId));
                await cache.RemoveAsync(CacheKeys.StadiumById(review.StadiumId));
                return null;

            case "stadium":
                // Стадион с историей бронирований не удаляем физически — снимаем с публикации
                var stadium = await stadiumRepository.GetByIdAsync(Guid.Parse(entityId));
                if (stadium == null) return "Stadium not found.";

                stadium.IsActive = false;
                stadium.IsApproved = false;
                stadium.ModerationComment = "Removed by moderation after a report.";
                await stadiumRepository.UpdateAsync(stadium);
                await cache.RemoveAsync(CacheKeys.StadiumById(stadium.Id));
                await cache.RemoveAsync(CacheKeys.AllStadiums);
                return null;

            default:
                return "Content of this type cannot be deleted. Use block_user instead.";
        }
    }

    private async Task BlockUserAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null || !user.IsActive)
            return;

        user.IsActive = false;
        user.RefreshToken = null;
        await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
        await userManager.UpdateAsync(user);
        await cache.RemoveAsync(CacheKeys.UserProfile(userId));
    }
}
