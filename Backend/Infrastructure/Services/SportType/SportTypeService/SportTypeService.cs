using System.Net;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.SportTypeDTOs;
using Domain.Entities;
using Infrastructure.SportTypes.Interfaces;
using Microsoft.Extensions.Logging;

namespace Infrastructure.SportTypes.Services;

public class SportTypeService(
    ISportTypeRepository sportTypeRepository,
    ILogger<SportTypeService> logger,
    IMapper mapper) : ISportTypeService
{
    public async Task<Response<List<GetSportTypeDTOs>>> GetAllSportTypesAsync()
    {
        try
        {
            var sportTypes = await sportTypeRepository.GetAllAsync();
            var dto = mapper.Map<List<GetSportTypeDTOs>>(sportTypes);
            return Response<List<GetSportTypeDTOs>>.Success(dto, "Sport types retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting all sport types");
            return Response<List<GetSportTypeDTOs>>.Fail("Failed to retrieve sport types.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetSportTypeDTOs>> GetSportTypeByIdAsync(Guid id)
    {
        try
        {
            var sportType = await sportTypeRepository.GetByIdAsync(id);
            if (sportType == null)
                return Response<GetSportTypeDTOs>.Fail("Sport type not found.", HttpStatusCode.NotFound);

            var dto = mapper.Map<GetSportTypeDTOs>(sportType);
            return Response<GetSportTypeDTOs>.Success(dto, "Sport type retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting sport type with id: {Id}", id);
            return Response<GetSportTypeDTOs>.Fail("Failed to retrieve sport type.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetSportTypeDTOs>> CreateSportTypeAsync(CreateSportTypeDTOs dto)
    {
        try
        {
            var existing = await sportTypeRepository.GetByNameAsync(dto.Name);
            if (existing != null)
                return Response<GetSportTypeDTOs>.Fail("Sport type with this name already exists.", HttpStatusCode.Conflict);

            var sportType = mapper.Map<SportType>(dto);
            sportType.Id = Guid.NewGuid();
            sportType.CreatedAt = DateTime.UtcNow;

            await sportTypeRepository.CreateAsync(sportType);

            var resultDto = mapper.Map<GetSportTypeDTOs>(sportType);
            return Response<GetSportTypeDTOs>.Created(resultDto, "Sport type created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating sport type");
            return Response<GetSportTypeDTOs>.Fail("Failed to create sport type.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetSportTypeDTOs>> UpdateSportTypeAsync(Guid id, UpdateSportTypeDTOs dto)
    {
        try
        {
            var sportType = await sportTypeRepository.GetByIdAsync(id);
            if (sportType == null)
                return Response<GetSportTypeDTOs>.Fail("Sport type not found.", HttpStatusCode.NotFound);

            if (!string.IsNullOrEmpty(dto.Name))
            {
                var existing = await sportTypeRepository.GetByNameAsync(dto.Name);
                if (existing != null && existing.Id != id)
                    return Response<GetSportTypeDTOs>.Fail("Sport type with this name already exists.", HttpStatusCode.Conflict);
            }

            mapper.Map(dto, sportType);
            await sportTypeRepository.UpdateAsync(sportType);

            var resultDto = mapper.Map<GetSportTypeDTOs>(sportType);
            return Response<GetSportTypeDTOs>.Success(resultDto, "Sport type updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating sport type with id: {Id}", id);
            return Response<GetSportTypeDTOs>.Fail("Failed to update sport type.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteSportTypeAsync(Guid id)
    {
        try
        {
            var sportType = await sportTypeRepository.GetByIdAsync(id);
            if (sportType == null)
                return Response<bool>.Fail("Sport type not found.", HttpStatusCode.NotFound);

            await sportTypeRepository.DeleteAsync(sportType);
            return Response<bool>.Success(true, "Sport type deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting sport type with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete sport type.", HttpStatusCode.InternalServerError);
        }
    }
}
