using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.ReviewDTOs;
using Domain.Filter;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.Reviews.Interfaces;

public interface IReviewService
{
    Task<PagedResponse<GetReviewDTOs>> GetAllReviewsAsync(ReviewFilter filter);
    Task<Response<GetReviewDTOs>> GetReviewByIdAsync(Guid id);
    Task<PagedResponse<GetReviewDTOs>> GetReviewsByStadiumIdAsync(Guid stadiumId, ValidFilter page);
    Task<PagedResponse<GetReviewDTOs>> GetMyReviewsAsync(ValidFilter page);
    Task<Response<double>> GetAverageRatingAsync(Guid stadiumId);
    Task<Response<GetReviewDTOs>> CreateReviewAsync(CreateReviewDTOs dto);
    Task<Response<GetReviewDTOs>> UpdateReviewAsync(Guid id, UpdateReviewDTOs dto);
    Task<Response<bool>> DeleteReviewAsync(Guid id);
    Task<PagedResponse<GetReviewDTOs>> GetStadiumReviewsAsync(Guid stadiumId, ReviewFilter filter); // с фильтрацией и сортировкой
    Task<Response<GetReviewDTOs>> AddOwnerResponseAsync(Guid id, OwnerResponseDTOs dto);
    Task<Response<GetReviewDTOs>> UploadPhotosAsync(Guid id, List<IFormFile> files);
}