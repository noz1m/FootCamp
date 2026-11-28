using Infrastructure.Statistics.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/stadiums/{stadiumId:guid}/statistics")]
[Authorize(Roles = "Manager,Admin")]
public class StatisticsController(
    IStatisticsService statisticsService,
    ILogger<StatisticsController> logger) : ControllerBase
{
    // Панель владельца: бронирования, доход по дням/месяцам, загруженность, средний рейтинг
    [HttpGet]
    public async Task<IActionResult> GetStadiumStatistics(
        Guid stadiumId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        logger.LogInformation("Getting statistics for stadium: {StadiumId}", stadiumId);
        var result = await statisticsService.GetStadiumStatisticsAsync(stadiumId, from, to);
        return StatusCode(result.StatusCode, result);
    }
}
