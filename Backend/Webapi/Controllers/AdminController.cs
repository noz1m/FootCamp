using Domain.DTOs.StadiumDTOs;
using Domain.Filter;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Statistics.Interfaces;
using Infrastructure.SystemLogs.Interfaces;
using Infrastructure.Users.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace WebApi.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Roles = "Admin")]
public class AdminController(
    IUserService userService,
    IStadiumService stadiumService,
    IStatisticsService statisticsService,
    ISystemLogService systemLogService,
    ILogger<AdminController> logger) : ControllerBase
{
    // ===== USERS =====

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] UserFilter filter)
    {
        logger.LogInformation("Admin: getting users");
        var result = await userService.GetUsersAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("users/{id}")]
    public async Task<IActionResult> GetUser(string id)
    {
        logger.LogInformation("Admin: getting user {Id}", id);
        var result = await userService.GetUserByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("users/{id}/block")]
    public async Task<IActionResult> BlockUser(string id)
    {
        logger.LogInformation("Admin: blocking user {Id}", id);
        var result = await userService.LockUserAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("users/{id}/unblock")]
    public async Task<IActionResult> UnblockUser(string id)
    {
        logger.LogInformation("Admin: unblocking user {Id}", id);
        var result = await userService.UnlockUserAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // ===== STADIUMS (модерация) =====

    [HttpGet("stadiums")]
    public async Task<IActionResult> GetStadiums([FromQuery] StadiumFilter filter)
    {
        logger.LogInformation("Admin: getting stadiums");
        var result = await stadiumService.GetAllStadiumsForAdminAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("stadiums/{id:guid}/approve")]
    public async Task<IActionResult> ApproveStadium(Guid id)
    {
        logger.LogInformation("Admin: approving stadium {Id}", id);
        var result = await stadiumService.ApproveStadiumAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPut("stadiums/{id:guid}/reject")]
    public async Task<IActionResult> RejectStadium(
        Guid id,
        [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] RejectStadiumDTOs? dto)
    {
        logger.LogInformation("Admin: rejecting stadium {Id}", id);
        var result = await stadiumService.RejectStadiumAsync(id, dto?.Reason);
        return StatusCode(result.StatusCode, result);
    }

    [HttpDelete("stadiums/{id:guid}")]
    public async Task<IActionResult> DeleteStadium(Guid id)
    {
        logger.LogInformation("Admin: deleting stadium {Id}", id);
        var result = await stadiumService.DeleteStadiumAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // ===== STATISTICS & LOGS =====

    [HttpGet("statistics")]
    public async Task<IActionResult> GetStatistics()
    {
        logger.LogInformation("Admin: getting platform statistics");
        var result = await statisticsService.GetPlatformStatisticsAsync();
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("logs")]
    public async Task<IActionResult> GetLogs([FromQuery] SystemLogFilter filter)
    {
        logger.LogInformation("Admin: getting system logs");
        var result = await systemLogService.GetLogsAsync(filter);
        return StatusCode(result.StatusCode, result);
    }
}
