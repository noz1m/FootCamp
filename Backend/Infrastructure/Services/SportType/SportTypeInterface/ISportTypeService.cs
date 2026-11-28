using Domain.ApiResponse;
using Domain.DTOs.SportTypeDTOs;

namespace Infrastructure.SportTypes.Interfaces;

public interface ISportTypeService
{
    Task<Response<List<GetSportTypeDTOs>>> GetAllSportTypesAsync();
    Task<Response<GetSportTypeDTOs>> GetSportTypeByIdAsync(Guid id);
    Task<Response<GetSportTypeDTOs>> CreateSportTypeAsync(CreateSportTypeDTOs dto);
    Task<Response<GetSportTypeDTOs>> UpdateSportTypeAsync(Guid id, UpdateSportTypeDTOs dto);
    Task<Response<bool>> DeleteSportTypeAsync(Guid id);
}
