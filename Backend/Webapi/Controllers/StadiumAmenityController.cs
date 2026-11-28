using Domain.DTOs.StadiumAmenityDTOs;
using Infrastructure.StadiumAmenities.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/stadiums/{stadiumId:guid}/amenities")]
public class StadiumAmenityController(
    IStadiumAmenityService amenityService,
    ILogger<StadiumAmenityController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid stadiumId)
    {
        logger.LogInformation("Getting amenities for stadium: {StadiumId}", stadiumId);
        var result = await amenityService.GetAmenitiesAsync(stadiumId);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost]
    public async Task<IActionResult> Create(Guid stadiumId, [FromBody] CreateStadiumAmenityDTOs dto)
    {
        logger.LogInformation("Adding amenity {Type} to stadium: {StadiumId}", dto.AmenityType, stadiumId);
        var result = await amenityService.CreateAmenityAsync(stadiumId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPut("{amenityId:guid}")]
    public async Task<IActionResult> Update(Guid stadiumId, Guid amenityId, [FromBody] UpdateStadiumAmenityDTOs dto)
    {
        logger.LogInformation("Updating amenity {AmenityId} of stadium: {StadiumId}", amenityId, stadiumId);
        var result = await amenityService.UpdateAmenityAsync(stadiumId, amenityId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpDelete("{amenityId:guid}")]
    public async Task<IActionResult> Delete(Guid stadiumId, Guid amenityId)
    {
        logger.LogInformation("Deleting amenity {AmenityId} of stadium: {StadiumId}", amenityId, stadiumId);
        var result = await amenityService.DeleteAmenityAsync(stadiumId, amenityId);
        return StatusCode(result.StatusCode, result);
    }
}
