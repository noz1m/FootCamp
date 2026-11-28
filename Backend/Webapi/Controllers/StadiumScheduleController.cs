using Domain.DTOs.StadiumScheduleDTOs;
using Infrastructure.StadiumSchedules.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/stadiums/{stadiumId:guid}")]
public class StadiumScheduleController(
    IStadiumScheduleService scheduleService,
    ILogger<StadiumScheduleController> logger) : ControllerBase
{
    [HttpGet("schedules")]
    public async Task<IActionResult> GetSchedules(Guid stadiumId)
    {
        logger.LogInformation("Getting schedules for stadium: {StadiumId}", stadiumId);
        var result = await scheduleService.GetSchedulesAsync(stadiumId);
        return StatusCode(result.StatusCode, result);
    }

    // Полная замена расписания работы (дни недели, часы)
    [Authorize(Roles = "Manager")]
    [HttpPut("schedules")]
    public async Task<IActionResult> SetSchedules(Guid stadiumId, [FromBody] List<CreateStadiumScheduleDTOs> dto)
    {
        logger.LogInformation("Setting {Count} schedule entries for stadium: {StadiumId}", dto.Count, stadiumId);
        var result = await scheduleService.SetSchedulesAsync(stadiumId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpDelete("schedules/{scheduleId:guid}")]
    public async Task<IActionResult> DeleteSchedule(Guid stadiumId, Guid scheduleId)
    {
        logger.LogInformation("Deleting schedule {ScheduleId} for stadium: {StadiumId}", scheduleId, stadiumId);
        var result = await scheduleService.DeleteScheduleAsync(stadiumId, scheduleId);
        return StatusCode(result.StatusCode, result);
    }

    // Доступные временные слоты на дату (с учётом расписания, броней и блокировок)
    [HttpGet("available-slots")]
    public async Task<IActionResult> GetAvailableSlots(
        Guid stadiumId,
        [FromQuery] DateTime date,
        [FromQuery] int slotMinutes = 60)
    {
        logger.LogInformation("Getting available slots for stadium {StadiumId} on {Date}", stadiumId, date);
        var result = await scheduleService.GetAvailableSlotsAsync(stadiumId, date, slotMinutes);
        return StatusCode(result.StatusCode, result);
    }
}
