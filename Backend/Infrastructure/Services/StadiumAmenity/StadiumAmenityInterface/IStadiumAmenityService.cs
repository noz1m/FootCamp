using Domain.ApiResponse;
using Domain.DTOs.StadiumAmenityDTOs;

namespace Infrastructure.StadiumAmenities.Interfaces;

public interface IStadiumAmenityService
{
    Task<Response<List<GetStadiumAmenityDTOs>>> GetAmenitiesAsync(Guid stadiumId);
    Task<Response<GetStadiumAmenityDTOs>> CreateAmenityAsync(Guid stadiumId, CreateStadiumAmenityDTOs dto);
    Task<Response<GetStadiumAmenityDTOs>> UpdateAmenityAsync(Guid stadiumId, Guid amenityId, UpdateStadiumAmenityDTOs dto);
    Task<Response<bool>> DeleteAmenityAsync(Guid stadiumId, Guid amenityId);
}
