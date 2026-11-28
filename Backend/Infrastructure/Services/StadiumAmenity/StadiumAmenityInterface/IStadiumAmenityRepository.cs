using Domain.Entities;

namespace Infrastructure.StadiumAmenities.Interfaces;

public interface IStadiumAmenityRepository
{
    Task<List<StadiumAmenity>> GetByStadiumIdAsync(Guid stadiumId);
    Task<List<StadiumAmenity>> GetByIdsAsync(Guid stadiumId, List<Guid> ids);
    Task<StadiumAmenity?> GetByIdAsync(Guid id);
    Task<int> CreateAsync(StadiumAmenity amenity);
    Task<int> UpdateAsync(StadiumAmenity amenity);
    Task<int> DeleteAsync(StadiumAmenity amenity);
}
