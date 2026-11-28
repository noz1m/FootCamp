using Domain.DTOs.ComputerClubDTOs;
using Domain.DTOs.SupportedGameDTOs;
using Domain.DTOs.WorkstationDTOs;
using Domain.Filter;
using Infrastructure.ComputerClubs.Interfaces;
using Infrastructure.SupportedGames.Interfaces;
using Infrastructure.Workstations.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/computer-clubs")]
public class ComputerClubController(
    IComputerClubService computerClubService,
    IWorkstationService workstationService,
    ISupportedGameService gameService,
    ILogger<ComputerClubController> logger) : ControllerBase
{
    // ===== CLUBS =====

    // Фильтры: цена, игра, тип мест, мин. RAM / GPU, рейтинг, расстояние
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] StadiumFilter filter)
    {
        logger.LogInformation("Getting computer clubs with filter");
        var result = await computerClubService.GetClubsAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        logger.LogInformation("Getting computer club with id: {Id}", id);
        var result = await computerClubService.GetClubByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateComputerClubDTOs dto)
    {
        logger.LogInformation("Creating computer club: {Name}", dto.Name);
        var result = await computerClubService.CreateClubAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateComputerClubDTOs dto)
    {
        logger.LogInformation("Updating computer club with id: {Id}", id);
        var result = await computerClubService.UpdateClubAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager,Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        logger.LogInformation("Deleting computer club with id: {Id}", id);
        var result = await computerClubService.DeleteClubAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // ===== WORKSTATIONS (ПК) =====

    [HttpGet("{id:guid}/workstations")]
    public async Task<IActionResult> GetWorkstations(Guid id, [FromQuery] string? type)
    {
        logger.LogInformation("Getting workstations for club: {Id}", id);
        var result = await workstationService.GetWorkstationsAsync(id, type);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("{id:guid}/workstations")]
    public async Task<IActionResult> CreateWorkstation(Guid id, [FromBody] CreateWorkstationDTOs dto)
    {
        logger.LogInformation("Adding workstation #{Number} to club: {Id}", dto.WorkstationNumber, id);
        var result = await workstationService.CreateWorkstationAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPut("{id:guid}/workstations/{pcId:guid}")]
    public async Task<IActionResult> UpdateWorkstation(Guid id, Guid pcId, [FromBody] UpdateWorkstationDTOs dto)
    {
        logger.LogInformation("Updating workstation {PcId} of club: {Id}", pcId, id);
        var result = await workstationService.UpdateWorkstationAsync(id, pcId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpDelete("{id:guid}/workstations/{pcId:guid}")]
    public async Task<IActionResult> DeleteWorkstation(Guid id, Guid pcId)
    {
        logger.LogInformation("Deleting workstation {PcId} of club: {Id}", pcId, id);
        var result = await workstationService.DeleteWorkstationAsync(id, pcId);
        return StatusCode(result.StatusCode, result);
    }

    // Статус каждого ПК на выбранное время: free / busy / blocked / unavailable
    [HttpGet("{id:guid}/workstations/availability")]
    public async Task<IActionResult> GetAvailability(
        Guid id,
        [FromQuery] DateTime date,
        [FromQuery] TimeOnly time,
        [FromQuery] double hours = 1,
        [FromQuery] string? type = null)
    {
        logger.LogInformation("Getting workstation availability for club {Id} on {Date} {Time}", id, date, time);
        var start = DateOnly.FromDateTime(date).ToDateTime(time);
        var result = await workstationService.GetAvailabilityAsync(id, start, start.AddHours(hours), type);
        return StatusCode(result.StatusCode, result);
    }

    // Схема зала с расположением ПК и текущей занятостью
    [HttpGet("{id:guid}/layout")]
    public async Task<IActionResult> GetLayout(Guid id, [FromQuery] DateTime? from, [FromQuery] DateTime? to)
    {
        logger.LogInformation("Getting layout for club: {Id}", id);
        var result = await workstationService.GetLayoutAsync(id, from, to);
        return StatusCode(result.StatusCode, result);
    }

    // ===== GAMES =====

    [HttpGet("{id:guid}/games")]
    public async Task<IActionResult> GetGames(Guid id)
    {
        logger.LogInformation("Getting games for club: {Id}", id);
        var result = await gameService.GetGamesAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("{id:guid}/games")]
    public async Task<IActionResult> AddGame(Guid id, [FromBody] CreateSupportedGameDTOs dto)
    {
        logger.LogInformation("Adding game {Game} to club: {Id}", dto.GameName, id);
        var result = await gameService.AddGameAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPut("{id:guid}/games/{gameId:guid}")]
    public async Task<IActionResult> UpdateGame(Guid id, Guid gameId, [FromBody] CreateSupportedGameDTOs dto)
    {
        logger.LogInformation("Updating game {GameId} of club: {Id}", gameId, id);
        var result = await gameService.UpdateGameAsync(id, gameId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpPost("{id:guid}/games/{gameId:guid}/icon")]
    public async Task<IActionResult> UploadGameIcon(Guid id, Guid gameId, IFormFile file)
    {
        logger.LogInformation("Uploading icon for game {GameId} of club: {Id}", gameId, id);
        var result = await gameService.UploadGameIconAsync(id, gameId, file);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize(Roles = "Manager")]
    [HttpDelete("{id:guid}/games/{gameId:guid}")]
    public async Task<IActionResult> DeleteGame(Guid id, Guid gameId)
    {
        logger.LogInformation("Removing game {GameId} from club: {Id}", gameId, id);
        var result = await gameService.DeleteGameAsync(id, gameId);
        return StatusCode(result.StatusCode, result);
    }
}
