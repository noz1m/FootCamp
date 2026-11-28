using Domain.Filter;
using Domain.Pagination;
using Domain.DTOs.MatchDTOs;
using Infrastructure.Matches.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/matches")]
[Route("api/meetings")] // встречи по ТЗ — тот же ресурс
public class MatchController(
    IMatchService matchService,
    ILogger<MatchController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] MatchFilter filter)
    {
        logger.LogInformation("Getting all matches");
        var result = await matchService.GetAllMatchesAsync(filter);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id)
    {
        logger.LogInformation("Getting match with id: {Id}", id);
        var result = await matchService.GetMatchByIdAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("stadium/{stadiumId:guid}")]
    public async Task<IActionResult> GetByStadium(Guid stadiumId, [FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting matches for stadium: {StadiumId}", stadiumId);
        var result = await matchService.GetMatchesByStadiumIdAsync(stadiumId, page);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpGet("my")]
    public async Task<IActionResult> GetMy([FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting matches of current user");
        var result = await matchService.GetMyMatchesAsync(page);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming([FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting upcoming matches");
        var result = await matchService.GetUpcomingMatchesAsync(page);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("past")]
    public async Task<IActionResult> GetPast([FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting past matches");
        var result = await matchService.GetPastMatchesAsync(page);
        return StatusCode(result.StatusCode, result);
    }

    [HttpGet("by-date")]
    public async Task<IActionResult> GetByDate([FromQuery] DateTime date, [FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting matches by date: {Date}", date);
        var result = await matchService.GetMatchesByDateAsync(date, page);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateMatchDTOs dto)
    {
        logger.LogInformation("Creating match at stadium: {StadiumId}", dto.StadiumId);
        var result = await matchService.CreateMatchAsync(dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateMatchDTOs dto)
    {
        logger.LogInformation("Updating match with id: {Id}", id);
        var result = await matchService.UpdateMatchAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("{id:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid id, [FromQuery] string status)
    {
        logger.LogInformation("Updating status for match {Id} to {Status}", id, status);
        var result = await matchService.UpdateMatchStatusAsync(id, status);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id)
    {
        logger.LogInformation("Cancelling match with id: {Id}", id);
        var result = await matchService.CancelMatchAsync(id);
        return StatusCode(result.StatusCode, result);
    }

    // Приглашение по email, username или ID пользователя (из поиска)
    [Authorize]
    [HttpPost("{id:guid}/invite")]
    public async Task<IActionResult> Invite(Guid id, [FromBody] InviteToMatchDTOs dto)
    {
        logger.LogInformation("Inviting user to match: {Id}", id);
        var result = await matchService.InviteAsync(id, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("invitations/{invitationId:guid}/accept")]
    public async Task<IActionResult> AcceptInvitation(Guid invitationId)
    {
        logger.LogInformation("Accepting invitation: {InvitationId}", invitationId);
        var result = await matchService.RespondToInvitationAsync(invitationId, true);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpPut("invitations/{invitationId:guid}/decline")]
    public async Task<IActionResult> DeclineInvitation(Guid invitationId)
    {
        logger.LogInformation("Declining invitation: {InvitationId}", invitationId);
        var result = await matchService.RespondToInvitationAsync(invitationId, false);
        return StatusCode(result.StatusCode, result);
    }

    // Роль участника (Captain, Support ...) и команда
    [Authorize]
    [HttpPut("{id:guid}/participants/{participantId:guid}")]
    public async Task<IActionResult> SetParticipantRole(Guid id, Guid participantId, [FromBody] SetParticipantRoleDTOs dto)
    {
        logger.LogInformation("Updating participant {ParticipantId} of match {Id}", participantId, id);
        var result = await matchService.SetParticipantRoleAsync(id, participantId, dto);
        return StatusCode(result.StatusCode, result);
    }

    [Authorize]
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id)
    {
        logger.LogInformation("Deleting match with id: {Id}", id);
        var result = await matchService.DeleteMatchAsync(id);
        return StatusCode(result.StatusCode, result);
    }
}