using Domain.DTOs.BlockedTimeDTOs;
using Infrastructure.BlockedTimes.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/stadiums/{stadiumId:guid}/blocked-times")]
public class BlockedTimeController(
    IBlockedTimeService blockedTimeService,
    ILogger<BlockedTimeController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(Guid stadiumId, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        logger.LogInformation("Getting blocked times for stadium: {StadiumId}", stadiumId);
        var result = await blockedTimeService.GetBlockedTimesAsync(stadiumId, from, to);
        return StatusCode(result.StatusCode, result);
    }

    // Блокировка времени (техобслуживание, личные нужды) — всего объекта или конкретного ПК
    [Authorize(Roles = "Manager")]
    [HttpPost]
    public async Task<IActionResult> Create(Guid stadiumId, [FromBody] CreateBlockedTimeDTOs dto)
    {
        logger.LogInformation("Blocking time for stadium: {StadiumId}", stadiumId);
        var result = await blockedTimeService.CreateBlockedTimeAsync(stadiumId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpDelete("{blockedTimeId:guid}")]
    public async Task<IActionResult> Delete(Guid stadiumId, Guid blockedTimeId)
    {
        logger.LogInformation("Removing blocked time {BlockedTimeId} for stadium: {StadiumId}", blockedTimeId, stadiumId);
        var result = await blockedTimeService.DeleteBlockedTimeAsync(stadiumId, blockedTimeId);
        return StatusCode(result.StatusCode, result);
    }
}
