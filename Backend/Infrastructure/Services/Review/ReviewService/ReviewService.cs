using Domain.Pagination;
using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.ReviewDTOs;
using Domain.Entities;
using Domain.Filter;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.Reviews.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Reviews.Services;

public class ReviewService(
    Infrastructure.Storage.IFileStorage fileStorage,
    IReviewRepository reviewRepository,
    IBookingRepository bookingRepository,
    IStadiumRepository stadiumRepository,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<ReviewService> logger,
    IMapper mapper) : IReviewService
{
    private const int MaxPhotosPerReview = 5;

    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task InvalidateStadiumCacheAsync(Guid stadiumId)
    {
        await cache.RemoveAsync(CacheKeys.StadiumReviews(stadiumId));
        await cache.RemoveAsync(CacheKeys.StadiumRating(stadiumId));
        await cache.RemoveAsync(CacheKeys.StadiumById(stadiumId));
    }

    private async Task<PagedResponse<GetReviewDTOs>> PageAsync(ReviewFilter filter, string message)
    {
        var result = await reviewRepository.GetAllAsync(filter);
        var dto = mapper.Map<List<GetReviewDTOs>>(result.Data ?? []);
        return PagedResponse<GetReviewDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, message);
    }

    public async Task<PagedResponse<GetReviewDTOs>> GetAllReviewsAsync(ReviewFilter filter)
    {
        try
        {
            return await PageAsync(filter, "Reviews retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting all reviews");
            return PagedResponse<GetReviewDTOs>.Fail("Failed to retrieve reviews.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReviewDTOs>> GetReviewByIdAsync(Guid id)
    {
        try
        {
            var review = await reviewRepository.GetByIdAsync(id);
            if (review == null)
                return Response<GetReviewDTOs>.Fail("Review not found.", HttpStatusCode.NotFound);

            var dto = mapper.Map<GetReviewDTOs>(review);
            return Response<GetReviewDTOs>.Success(dto, "Review retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting review with id: {Id}", id);
            return Response<GetReviewDTOs>.Fail("Failed to retrieve review.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetReviewDTOs>> GetReviewsByStadiumIdAsync(Guid stadiumId, ValidFilter page)
    {
        try
        {
            return await PageAsync(new ReviewFilter { StadiumId = stadiumId, PageNumber = page.PageNumber, PageSize = page.PageSize },
                "Stadium reviews retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting reviews for stadium: {StadiumId}", stadiumId);
            return PagedResponse<GetReviewDTOs>.Fail("Failed to retrieve reviews.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetReviewDTOs>> GetMyReviewsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetReviewDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new ReviewFilter { UserId = userId, PageNumber = page.PageNumber, PageSize = page.PageSize },
                "Your reviews retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user reviews");
            return PagedResponse<GetReviewDTOs>.Fail("Failed to retrieve reviews.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<double>> GetAverageRatingAsync(Guid stadiumId)
    {
        try
        {
            var cacheKey = CacheKeys.StadiumRating(stadiumId);
            var cached = await cache.GetAsync<double?>(cacheKey);
            if (cached.HasValue)
            {
                logger.LogInformation("Average rating for stadium {StadiumId} retrieved from cache.", stadiumId);
                return Response<double>.Success(cached.Value, "Average rating retrieved successfully.");
            }

            var rating = await reviewRepository.GetAverageRatingByStadiumIdAsync(stadiumId);
            await cache.SetAsync(cacheKey, rating, TimeSpan.FromMinutes(20));

            return Response<double>.Success(rating, "Average rating retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting average rating for stadium: {StadiumId}", stadiumId);
            return Response<double>.Fail("Failed to retrieve average rating.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReviewDTOs>> CreateReviewAsync(CreateReviewDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetReviewDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(dto.StadiumId);
            if (stadium == null)
                return Response<GetReviewDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            var hasReviewed = await reviewRepository.HasUserReviewedStadiumAsync(userId, dto.StadiumId);
            if (hasReviewed)
                return Response<GetReviewDTOs>.Fail("You have already reviewed this stadium.", HttpStatusCode.Conflict);

            // Отзыв можно оставить только после завершённого бронирования
            var completedBookings = await bookingRepository.GetCompletedByUserAndStadiumAsync(userId, dto.StadiumId);
            if (completedBookings.Count == 0)
                return Response<GetReviewDTOs>.Fail("You can leave a review only after a completed booking at this stadium.", HttpStatusCode.BadRequest);

            var booking = dto.BookingId != null
                ? completedBookings.FirstOrDefault(b => b.Id == dto.BookingId)
                : completedBookings.First();
            if (booking == null)
                return Response<GetReviewDTOs>.Fail("Booking not found or not completed yet.", HttpStatusCode.BadRequest);

            if (await reviewRepository.IsBookingReviewedAsync(booking.Id))
                return Response<GetReviewDTOs>.Fail("This booking has already been reviewed.", HttpStatusCode.Conflict);

            var review = mapper.Map<Review>(dto);
            review.Id = Guid.NewGuid();
            review.UserId = userId;
            review.BookingId = booking.Id;
            review.CreatedAt = DateTime.UtcNow;

            await reviewRepository.CreateAsync(review);
            await InvalidateStadiumCacheAsync(dto.StadiumId);

            // Уведомление владельцу о новом отзыве
            await notificationService.NotifyAsync(stadium.OwnerId, "review_received", "New review",
                $"Your venue '{stadium.Name}' received a new {dto.Rating}-star review." +
                (string.IsNullOrEmpty(dto.Comment) ? string.Empty : $" \"{dto.Comment}\""));

            var result = await reviewRepository.GetByIdAsync(review.Id);
            var resultDto = mapper.MapOrDefault<GetReviewDTOs>(result);
            return Response<GetReviewDTOs>.Success(resultDto, "Review created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating review");
            return Response<GetReviewDTOs>.Fail("Failed to create review.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReviewDTOs>> UpdateReviewAsync(Guid id, UpdateReviewDTOs dto)
    {
        try
        {
            var review = await reviewRepository.GetByIdAsync(id);
            if (review == null)
                return Response<GetReviewDTOs>.Fail("Review not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetReviewDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (review.UserId != userId)
                return Response<GetReviewDTOs>.Fail("You are not authorized to update this review.", HttpStatusCode.Forbidden);

            if (dto.Rating is < 1 or > 5 || dto.PcQualityRating is < 1 or > 5 || dto.AtmosphereRating is < 1 or > 5)
                return Response<GetReviewDTOs>.Fail("Ratings must be between 1 and 5.", HttpStatusCode.BadRequest);

            if (dto.Comment is { Length: > 1000 })
                return Response<GetReviewDTOs>.Fail("Comment cannot exceed 1000 characters.", HttpStatusCode.BadRequest);

            mapper.Map(dto, review);
            review.UpdatedAt = DateTime.UtcNow;
            await reviewRepository.UpdateAsync(review);
            await InvalidateStadiumCacheAsync(review.StadiumId);

            var result = await reviewRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetReviewDTOs>(result);
            return Response<GetReviewDTOs>.Success(resultDto, "Review updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating review with id: {Id}", id);
            return Response<GetReviewDTOs>.Fail("Failed to update review.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteReviewAsync(Guid id)
    {
        try
        {
            var review = await reviewRepository.GetByIdAsync(id);
            if (review == null)
                return Response<bool>.Fail("Review not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            // Удалить может автор или администратор (модерация отзывов)
            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (review.UserId != userId && !isAdmin)
                return Response<bool>.Fail("You are not authorized to delete this review.", HttpStatusCode.Forbidden);

            await reviewRepository.DeleteAsync(review);
            await InvalidateStadiumCacheAsync(review.StadiumId);

            return Response<bool>.Success(true, "Review deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting review with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete review.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetReviewDTOs>> GetStadiumReviewsAsync(Guid stadiumId, ReviewFilter filter)
    {
        try
        {
            filter.StadiumId = stadiumId;
            var result = await reviewRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetReviewDTOs>>(result.Data ?? []);

            return PagedResponse<GetReviewDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Stadium reviews retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting filtered reviews for stadium: {StadiumId}", stadiumId);
            return PagedResponse<GetReviewDTOs>.Fail("Failed to retrieve reviews.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReviewDTOs>> AddOwnerResponseAsync(Guid id, OwnerResponseDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetReviewDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var review = await reviewRepository.GetByIdAsync(id);
            if (review == null)
                return Response<GetReviewDTOs>.Fail("Review not found.", HttpStatusCode.NotFound);

            if (review.Stadium.OwnerId != userId)
                return Response<GetReviewDTOs>.Fail("Only the stadium owner can respond to this review.", HttpStatusCode.Forbidden);

            review.OwnerResponse = dto.Response;
            review.OwnerRespondedAt = DateTime.UtcNow;
            await reviewRepository.UpdateAsync(review);
            await InvalidateStadiumCacheAsync(review.StadiumId);

            await notificationService.NotifyAsync(review.UserId, "review_received", "Owner replied to your review",
                $"The owner of '{review.Stadium.Name}' replied to your review: \"{dto.Response}\"");

            var result = await reviewRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetReviewDTOs>(result);
            return Response<GetReviewDTOs>.Success(resultDto, "Response added successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while adding owner response to review {Id}", id);
            return Response<GetReviewDTOs>.Fail("Failed to add response.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetReviewDTOs>> UploadPhotosAsync(Guid id, List<IFormFile> files)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetReviewDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var review = await reviewRepository.GetByIdAsync(id);
            if (review == null)
                return Response<GetReviewDTOs>.Fail("Review not found.", HttpStatusCode.NotFound);

            if (review.UserId != userId)
                return Response<GetReviewDTOs>.Fail("You can add photos only to your own review.", HttpStatusCode.Forbidden);

            if (files.Count == 0)
                return Response<GetReviewDTOs>.Fail("No files provided.", HttpStatusCode.BadRequest);

            if (review.Photos.Count + files.Count > MaxPhotosPerReview)
                return Response<GetReviewDTOs>.Fail(
                    $"Maximum {MaxPhotosPerReview} photos allowed per review, currently {review.Photos.Count}.", HttpStatusCode.BadRequest);

            var extensions = new List<string>();
            foreach (var file in files)
            {
                var (extension, error) = await Infrastructure.Helpers.UploadValidator.ValidateAsync(file, Infrastructure.Helpers.UploadKind.ImageOrVideo);
                if (error != null)
                    return Response<GetReviewDTOs>.Fail(error, HttpStatusCode.BadRequest);
                extensions.Add(extension!);
            }

            for (var i = 0; i < files.Count; i++)
            {
                string url;
                await using (var stream = files[i].OpenReadStream())
                    url = await fileStorage.SaveAsync(stream, "reviews", extensions[i]);

                await reviewRepository.AddPhotoAsync(new ReviewPhoto
                {
                    Id = Guid.NewGuid(),
                    ReviewId = id,
                    PhotoUrl = url,
                    CreatedAt = DateTime.UtcNow
                });
            }

            await InvalidateStadiumCacheAsync(review.StadiumId);

            var result = await reviewRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetReviewDTOs>(result);
            return Response<GetReviewDTOs>.Success(resultDto, $"{files.Count} photos uploaded successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while uploading photos for review {Id}", id);
            return Response<GetReviewDTOs>.Fail("Failed to upload photos.", HttpStatusCode.InternalServerError);
        }
    }
}
