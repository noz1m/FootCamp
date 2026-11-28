using Domain.Pagination;
using Domain.DTOs.ReviewDTOs;
using Domain.Filter;
using Infrastructure.Reviews.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/reviews")]
public class ReviewController(
    IReviewService reviewService,
    ILogger<ReviewController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ReviewFilter filter)
    {
        logger.LogInformation("Getting all reviews");
        var result = await reviewService.GetAllReviewsAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        logger.LogInformation("Getting review with id: {Id}", id);
        var result = await reviewService.GetReviewByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("stadium/{stadiumId:guid}")]
    public async Task<IActionResult> GetByStadium(Guid stadiumId, [FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting reviews for stadium: {StadiumId}", stadiumId);
        var result = await reviewService.GetReviewsByStadiumIdAsync(stadiumId, page);
        return StatusCode(result.StatusCode, result);
    }

    // Отзывы стадиона с фильтрацией (рейтинг, с фото/комментарием) и сортировкой (дата, рейтинг)
    [HttpGet("/api/stadiums/{stadiumId:guid}/reviews")]
    public async Task<IActionResult> GetStadiumReviews(Guid stadiumId, [FromQuery] ReviewFilter filter)
    {
        logger.LogInformation("Getting filtered reviews for stadium: {StadiumId}", stadiumId);
        var result = await reviewService.GetStadiumReviewsAsync(stadiumId, filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("stadium/{stadiumId:guid}/rating")]
    public async Task<IActionResult> GetAverageRating(Guid stadiumId)
    {
        logger.LogInformation("Getting average rating for stadium: {StadiumId}", stadiumId);
        var result = await reviewService.GetAverageRatingAsync(stadiumId);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMyReviews([FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting current user reviews");
        var result = await reviewService.GetMyReviewsAsync(page);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReviewDTOs dto)
    {
        logger.LogInformation("Creating review for stadium: {StadiumId}", dto.StadiumId);
        var result = await reviewService.CreateReviewAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateReviewDTOs dto)
    {
        logger.LogInformation("Updating review with id: {Id}", id);
        var result = await reviewService.UpdateReviewAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("{id:guid}/owner-response")]
    public async Task<IActionResult> OwnerResponse(Guid id, [FromBody] OwnerResponseDTOs dto)
    {
        logger.LogInformation("Owner responding to review: {Id}", id);
        var result = await reviewService.AddOwnerResponseAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPost("{id:guid}/photos")]
    public async Task<IActionResult> UploadPhotos(Guid id, List<IFormFile> files)
    {
        logger.LogInformation("Uploading {Count} photos for review: {Id}", files.Count, id);
        var result = await reviewService.UploadPhotosAsync(id, files);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        logger.LogInformation("Deleting review with id: {Id}", id);
        var result = await reviewService.DeleteReviewAsync(id);
        return StatusCode(result.StatusCode, result);
    }
}