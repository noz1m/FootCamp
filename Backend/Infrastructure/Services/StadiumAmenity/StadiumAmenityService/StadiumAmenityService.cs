using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.StadiumAmenityDTOs;
using Domain.Entities;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.StadiumAmenities.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.StadiumAmenities.Services;

public class StadiumAmenityService(
    IStadiumAmenityRepository amenityRepository,
    IStadiumRepository stadiumRepository,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<StadiumAmenityService> logger,
    IMapper mapper) : IStadiumAmenityService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    public async Task<Response<List<GetStadiumAmenityDTOs>>> GetAmenitiesAsync(Guid stadiumId)
    {
        try
        {
            var amenities = await amenityRepository.GetByStadiumIdAsync(stadiumId);
            var dto = mapper.Map<List<GetStadiumAmenityDTOs>>(amenities);
            return Response<List<GetStadiumAmenityDTOs>>.Success(dto, "Amenities retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting amenities for stadium: {StadiumId}", stadiumId);
            return Response<List<GetStadiumAmenityDTOs>>.Fail("Failed to retrieve amenities.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetStadiumAmenityDTOs>> CreateAmenityAsync(Guid stadiumId, CreateStadiumAmenityDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetStadiumAmenityDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<GetStadiumAmenityDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != userId)
                return Response<GetStadiumAmenityDTOs>.Fail("You are not authorized to manage this stadium's amenities.", HttpStatusCode.Forbidden);

            var amenity = mapper.Map<StadiumAmenity>(dto);
            amenity.Id = Guid.NewGuid();
            amenity.StadiumId = stadiumId;

            await amenityRepository.CreateAsync(amenity);
            await cache.RemoveAsync(CacheKeys.StadiumById(stadiumId));

            var resultDto = mapper.Map<GetStadiumAmenityDTOs>(amenity);
            return Response<GetStadiumAmenityDTOs>.Created(resultDto, "Amenity created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating amenity for stadium: {StadiumId}", stadiumId);
            return Response<GetStadiumAmenityDTOs>.Fail("Failed to create amenity.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetStadiumAmenityDTOs>> UpdateAmenityAsync(Guid stadiumId, Guid amenityId, UpdateStadiumAmenityDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetStadiumAmenityDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<GetStadiumAmenityDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != userId)
                return Response<GetStadiumAmenityDTOs>.Fail("You are not authorized to manage this stadium's amenities.", HttpStatusCode.Forbidden);

            var amenity = await amenityRepository.GetByIdAsync(amenityId);
            if (amenity == null || amenity.StadiumId != stadiumId)
                return Response<GetStadiumAmenityDTOs>.Fail("Amenity not found.", HttpStatusCode.NotFound);

            if (dto.AdditionalPrice < 0)
                return Response<GetStadiumAmenityDTOs>.Fail("Additional price must be 0 or greater.", HttpStatusCode.BadRequest);

            mapper.Map(dto, amenity);
            await amenityRepository.UpdateAsync(amenity);
            await cache.RemoveAsync(CacheKeys.StadiumById(stadiumId));

            var resultDto = mapper.Map<GetStadiumAmenityDTOs>(amenity);
            return Response<GetStadiumAmenityDTOs>.Success(resultDto, "Amenity updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating amenity {AmenityId}", amenityId);
            return Response<GetStadiumAmenityDTOs>.Fail("Failed to update amenity.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteAmenityAsync(Guid stadiumId, Guid amenityId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return Response<bool>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != userId)
                return Response<bool>.Fail("You are not authorized to manage this stadium's amenities.", HttpStatusCode.Forbidden);

            var amenity = await amenityRepository.GetByIdAsync(amenityId);
            if (amenity == null || amenity.StadiumId != stadiumId)
                return Response<bool>.Fail("Amenity not found.", HttpStatusCode.NotFound);

            await amenityRepository.DeleteAsync(amenity);
            await cache.RemoveAsync(CacheKeys.StadiumById(stadiumId));

            return Response<bool>.Success(true, "Amenity deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting amenity {AmenityId}", amenityId);
            return Response<bool>.Fail("Failed to delete amenity.", HttpStatusCode.InternalServerError);
        }
    }
}
