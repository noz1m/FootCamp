using Domain.Pagination;
using Domain.DTOs.ReportDTOs;
using Domain.Filter;
using Infrastructure.Reports.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize]
public class ReportController(
    IReportService reportService,
    ILogger<ReportController> logger) : ControllerBase
{
    // Жалоба на отзыв, стадион или пользователя
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateReportDTOs dto)
    {
        logger.LogInformation("Creating report on {EntityType} {EntityId}", dto.EntityType, dto.EntityId);
        var result = await reportService.CreateReportAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting reports of current user");
        var result = await reportService.GetMyReportsAsync(page);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] ReportFilter filter)
    {
        logger.LogInformation("Admin: getting reports");
        var result = await reportService.GetReportsAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        logger.LogInformation("Admin: getting report {Id}", id);
        var result = await reportService.GetReportByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // Решение по жалобе: удалить контент, заблокировать пользователя или отклонить жалобу
    [Authorize(Roles = "Admin")]
    [HttpPut("{id:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] ResolveReportDTOs dto)
    {
        logger.LogInformation("Admin: resolving report {Id} with action {Action}", id, dto.Action);
        var result = await reportService.ResolveReportAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }
}
