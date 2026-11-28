using Domain.DTOs.SportTypeDTOs;
using Infrastructure.SportTypes.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/sport-types")]
public class SportTypeController(
    ISportTypeService sportTypeService,
    ILogger<SportTypeController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        logger.LogInformation("Getting all sport types");
        var result = await sportTypeService.GetAllSportTypesAsync();
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        logger.LogInformation("Getting sport type with id: {Id}", id);
        var result = await sportTypeService.GetSportTypeByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSportTypeDTOs dto)
    {
        logger.LogInformation("Admin: creating sport type: {Name}", dto.Name);
        var result = await sportTypeService.CreateSportTypeAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSportTypeDTOs dto)
    {
        logger.LogInformation("Admin: updating sport type with id: {Id}", id);
        var result = await sportTypeService.UpdateSportTypeAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        logger.LogInformation("Admin: deleting sport type with id: {Id}", id);
        var result = await sportTypeService.DeleteSportTypeAsync(id);
        return StatusCode(result.StatusCode, result);
    }
}
