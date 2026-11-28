using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.StadiumDTOs;
using Domain.Filter;

namespace Infrastructure.Stadiums.Interfaces;

public interface IStadiumService
{
    Task<PagedResponse<GetStadiumDTOs>> GetAllStadiumsAsync(StadiumFilter filter);           // публичный список (только одобренные и активные)
    Task<PagedResponse<GetStadiumDTOs>> GetAllStadiumsForAdminAsync(StadiumFilter filter);   // админ — все стадионы
    Task<Response<GetStadiumDTOs>> GetStadiumByIdAsync(Guid id);
    Task<Response<List<GetStadiumDTOs>>> GetMyStadiumsAsync();
    Task<PagedResponse<GetStadiumDTOs>> SearchStadiumsAsync(string searchTerm, ValidFilter page);
    Task<PagedResponse<GetStadiumDTOs>> GetAvailableStadiumsAsync(DateTime startTime, DateTime endTime, ValidFilter page);
    Task<PagedResponse<GetStadiumDTOs>> GetStadiumsByLocationAsync(string location, ValidFilter page);
    Task<PagedResponse<GetStadiumDTOs>> GetStadiumsByPriceRangeAsync(decimal minPrice, decimal maxPrice, ValidFilter page);
    Task<Response<GetStadiumDTOs>> CreateStadiumAsync(CreateStadiumDTOs dto);
    Task<Response<GetStadiumDTOs>> UpdateStadiumAsync(Guid id, UpdateStadiumDTOs dto);
    Task<Response<bool>> DeleteStadiumAsync(Guid id);
    Task<Response<bool>> ActivateStadiumAsync(Guid id);
    Task<Response<bool>> DeactivateStadiumAsync(Guid id);
    Task<Response<bool>> ApproveStadiumAsync(Guid id);
    Task<Response<bool>> RejectStadiumAsync(Guid id, string? reason);
}