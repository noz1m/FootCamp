using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.MatchDTOs;
using Domain.DTOs.MatchRequestDTOs;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.MatchRequests.Interfaces;
using Infrastructure.Matches.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.SupportedGames.Interfaces;
using Infrastructure.Users.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Matches.Services;

public class MatchService(
    IMatchRepository matchRepository,
    IMatchRequestRepository matchRequestRepository,
    IBookingRepository bookingRepository,
    IStadiumRepository stadiumRepository,
    ISupportedGameRepository gameRepository,
    IUserRepository userRepository,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<MatchService> logger,
    IMapper mapper) : IMatchService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private bool IsAdmin() => httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;

    private async Task<PagedResponse<GetMatchDTOs>> PageAsync(MatchFilter filter, string message)
    {
        var result = await matchRepository.GetAllAsync(filter);
        var dto = mapper.Map<List<GetMatchDTOs>>(result.Data ?? []);
        return PagedResponse<GetMatchDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, message);
    }

    // Общие списки: приватные встречи видит только админ (свои — через /my)
    private async Task<PagedResponse<GetMatchDTOs>> PublicPageAsync(MatchFilter filter, string message)
    {
        try
        {
            if (!IsAdmin())
                filter.IsPublic = true;
            if (filter.From != null) filter.From = ScheduleHelper.ToUtc(filter.From.Value);
            if (filter.To != null) filter.To = ScheduleHelper.ToUtc(filter.To.Value);
            return await PageAsync(filter, message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting matches");
            return PagedResponse<GetMatchDTOs>.Fail("Failed to retrieve matches.", HttpStatusCode.InternalServerError);
        }
    }

    public Task<PagedResponse<GetMatchDTOs>> GetAllMatchesAsync(MatchFilter filter) =>
        PublicPageAsync(filter, "Matches retrieved successfully.");

    public async Task<Response<GetMatchDTOs>> GetMatchByIdAsync(Guid id)
    {
        try
        {
            var match = await matchRepository.GetByIdAsync(id);
            if (match == null)
                return Response<GetMatchDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            // Приватную встречу видят только организатор, участники, приглашённые и админ
            if (!match.IsPublic)
            {
                var userId = GetCurrentUserId();
                var involved = userId != null && (match.CreatorId == userId ||
                    match.Requests.Any(r => r.UserId == userId && r.Status is "approved" or "accepted" or "invited"));
                if (!involved && !IsAdmin())
                    return Response<GetMatchDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);
            }

            var dto = mapper.Map<GetMatchDTOs>(match);
            return Response<GetMatchDTOs>.Success(dto, "Match retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting match with id: {Id}", id);
            return Response<GetMatchDTOs>.Fail("Failed to retrieve match.", HttpStatusCode.InternalServerError);
        }
    }

    public Task<PagedResponse<GetMatchDTOs>> GetMatchesByStadiumIdAsync(Guid stadiumId, ValidFilter page) =>
        PublicPageAsync(new MatchFilter { StadiumId = stadiumId, SortDescending = true, PageNumber = page.PageNumber, PageSize = page.PageSize },
            "Stadium matches retrieved successfully.");

    public Task<PagedResponse<GetMatchDTOs>> GetUpcomingMatchesAsync(ValidFilter page) =>
        PublicPageAsync(new MatchFilter { From = DateTime.UtcNow, ExcludeCancelled = true, PageNumber = page.PageNumber, PageSize = page.PageSize },
            "Upcoming matches retrieved successfully.");

    public Task<PagedResponse<GetMatchDTOs>> GetPastMatchesAsync(ValidFilter page) =>
        PublicPageAsync(new MatchFilter { To = DateTime.UtcNow, SortDescending = true, PageNumber = page.PageNumber, PageSize = page.PageSize },
            "Past matches retrieved successfully.");

    // Встречи за местный календарный день
    public Task<PagedResponse<GetMatchDTOs>> GetMatchesByDateAsync(DateTime date, ValidFilter page)
    {
        var (dayStart, dayEnd) = ScheduleHelper.LocalDayRange(DateOnly.FromDateTime(date));
        return PublicPageAsync(new MatchFilter
        {
            From = dayStart,
            To = dayEnd.AddTicks(-1),
            PageNumber = page.PageNumber,
            PageSize = page.PageSize
        }, "Matches retrieved successfully.");
    }

    public async Task<Response<GetMatchDTOs>> CreateMatchAsync(CreateMatchDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetMatchDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            // Встреча на основе бронирования: стадион и время берутся из брони
            if (dto.BookingId != null)
            {
                var booking = await bookingRepository.GetByIdAsync(dto.BookingId.Value);
                if (booking == null)
                    return Response<GetMatchDTOs>.Fail("Booking not found.", HttpStatusCode.NotFound);

                if (booking.UserId != userId)
                    return Response<GetMatchDTOs>.Fail("You can create a meeting only for your own booking.", HttpStatusCode.Forbidden);

                if (booking.Status is "cancelled" or "completed")
                    return Response<GetMatchDTOs>.Fail($"Cannot create a meeting for a {booking.Status} booking.", HttpStatusCode.BadRequest);

                dto.StadiumId = booking.StadiumId;
                dto.MatchTime = booking.StartTime;
            }

            var stadium = await stadiumRepository.GetByIdAsync(dto.StadiumId);
            if (stadium == null)
                return Response<GetMatchDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            dto.MatchTime = ScheduleHelper.ToUtc(dto.MatchTime);
            if (dto.MatchTime < DateTime.UtcNow)
                return Response<GetMatchDTOs>.Fail("Match time cannot be in the past.", HttpStatusCode.BadRequest);

            // Для киберспорта игра выбирается из списка установленных в клубе
            if (dto.GameId != null)
            {
                var game = await gameRepository.GetByIdAsync(dto.GameId.Value);
                if (game == null || game.ClubId != stadium.Id || !game.IsInstalled)
                    return Response<GetMatchDTOs>.Fail("Game is not installed in this club.", HttpStatusCode.BadRequest);
            }

            var match = mapper.Map<Match>(dto);
            match.Id = Guid.NewGuid();
            match.CreatorId = userId;
            match.SportTypeId = dto.SportTypeId ?? stadium.SportTypeId;
            match.TournamentFormat = dto.TournamentFormat?.ToLower();
            match.SkillLevel = dto.SkillLevel?.ToLower();
            match.CurrentPlayers = 1;
            match.Status = "open";
            match.CreatedAt = DateTime.UtcNow;

            await matchRepository.CreateAsync(match);

            var result = await matchRepository.GetByIdAsync(match.Id);
            var resultDto = mapper.MapOrDefault<GetMatchDTOs>(result);

            return Response<GetMatchDTOs>.Success(resultDto, "Match created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating match");
            return Response<GetMatchDTOs>.Fail("Failed to create match.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchDTOs>> UpdateMatchAsync(Guid id, UpdateMatchDTOs dto)
    {
        try
        {
            var match = await matchRepository.GetByIdAsync(id);
            if (match == null)
                return Response<GetMatchDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetMatchDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (match.CreatorId != userId)
                return Response<GetMatchDTOs>.Fail("You are not authorized to update this match.", HttpStatusCode.Forbidden);

            mapper.Map(dto, match);
            await matchRepository.UpdateAsync(match);

            var result = await matchRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetMatchDTOs>(result);

            return Response<GetMatchDTOs>.Success(resultDto, "Match updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating match with id: {Id}", id);
            return Response<GetMatchDTOs>.Fail("Failed to update match.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> UpdateMatchStatusAsync(Guid id, string status)
    {
        try
        {
            var match = await matchRepository.GetByIdAsync(id);
            if (match == null)
                return Response<bool>.Fail("Match not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (match.CreatorId != userId)
                return Response<bool>.Fail("You are not authorized to update this match.", HttpStatusCode.Forbidden);

            match.Status = status;
            await matchRepository.UpdateAsync(match);

            return Response<bool>.Success(true, "Match status updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating match status with id: {Id}", id);
            return Response<bool>.Fail("Failed to update match status.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteMatchAsync(Guid id)
    {
        try
        {
            var match = await matchRepository.GetByIdAsync(id);
            if (match == null)
                return Response<bool>.Fail("Match not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (match.CreatorId != userId)
                return Response<bool>.Fail("You are not authorized to delete this match.", HttpStatusCode.Forbidden);

            var participants = match.Requests
                .Where(r => r.Status is "approved" or "accepted" or "invited")
                .Select(r => r.UserId)
                .ToList();

            await matchRepository.DeleteAsync(match);

            foreach (var participantId in participants)
                await notificationService.NotifyAsync(participantId, "meeting_cancelled", "Meeting cancelled",
                    $"The meeting '{match.Title ?? match.Stadium.Name}' on {match.MatchTime:dd MMM yyyy, HH:mm} UTC was cancelled by the organizer.");

            return Response<bool>.Success(true, "Match deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting match with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete match.", HttpStatusCode.InternalServerError);
        }
    }

    // Мои встречи: созданные и те, где я подтверждённый участник (включая приватные)
    public async Task<PagedResponse<GetMatchDTOs>> GetMyMatchesAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetMatchDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new MatchFilter
            {
                ParticipantId = userId,
                SortDescending = true,
                PageNumber = page.PageNumber,
                PageSize = page.PageSize
            }, "Your matches retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user matches");
            return PagedResponse<GetMatchDTOs>.Fail("Failed to retrieve matches.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> CancelMatchAsync(Guid id)
    {
        try
        {
            var match = await matchRepository.GetByIdAsync(id);
            if (match == null)
                return Response<bool>.Fail("Match not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (match.CreatorId != userId)
                return Response<bool>.Fail("Only the organizer can cancel this match.", HttpStatusCode.Forbidden);

            if (match.Status is "cancelled" or "completed")
                return Response<bool>.Fail($"Match is already {match.Status}.", HttpStatusCode.BadRequest);

            var participants = match.Requests
                .Where(r => r.Status is "approved" or "accepted" or "invited")
                .ToList();

            match.Status = "cancelled";
            match.Requests = []; // сохраняем только саму встречу, без графа участников
            await matchRepository.UpdateAsync(match);

            foreach (var participant in participants)
                await notificationService.NotifyAsync(participant.UserId, "meeting_cancelled", "Meeting cancelled",
                    $"The meeting '{match.Title ?? match.Stadium.Name}' on {match.MatchTime:dd MMM yyyy, HH:mm} UTC was cancelled by the organizer.");

            return Response<bool>.Success(true, "Match cancelled successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while cancelling match with id: {Id}", id);
            return Response<bool>.Fail("Failed to cancel match.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchRequestDTOs>> InviteAsync(Guid matchId, InviteToMatchDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetMatchRequestDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var match = await matchRepository.GetByIdAsync(matchId);
            if (match == null)
                return Response<GetMatchRequestDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            if (match.CreatorId != userId)
                return Response<GetMatchRequestDTOs>.Fail("Only the organizer can invite players.", HttpStatusCode.Forbidden);

            if (match.Status != "open")
                return Response<GetMatchRequestDTOs>.Fail($"Cannot invite players to a {match.Status} match.", HttpStatusCode.BadRequest);

            // Поиск приглашаемого: по ID (из поиска), email или username
            ApplicationUser? invitee = null;
            if (!string.IsNullOrEmpty(dto.UserId))
                invitee = await userRepository.GetByIdAsync(dto.UserId);
            else if (!string.IsNullOrEmpty(dto.Email))
                invitee = await userRepository.GetByEmailAsync(dto.Email);
            else if (!string.IsNullOrEmpty(dto.UserName))
                invitee = await userRepository.GetByUserNameAsync(dto.UserName);
            else
                return Response<GetMatchRequestDTOs>.Fail("Specify email, username or user ID.", HttpStatusCode.BadRequest);

            if (invitee == null || !invitee.IsActive)
                return Response<GetMatchRequestDTOs>.Fail("User not found.", HttpStatusCode.NotFound);

            if (invitee.Id == userId)
                return Response<GetMatchRequestDTOs>.Fail("You cannot invite yourself.", HttpStatusCode.BadRequest);

            var existing = await matchRequestRepository.GetByUserAndMatchAsync(invitee.Id, matchId);
            if (existing != null && existing.Status is not ("declined" or "rejected" or "cancelled"))
                return Response<GetMatchRequestDTOs>.Fail("This user is already invited or participating.", HttpStatusCode.Conflict);

            var invitation = existing ?? new MatchRequest { Id = Guid.NewGuid(), MatchId = matchId, UserId = invitee.Id };
            invitation.Type = "invitation";
            invitation.Status = "invited";
            invitation.InvitedById = userId;
            invitation.CreatedAt = DateTime.UtcNow;
            invitation.ResponsedAt = null;

            if (existing == null)
                await matchRequestRepository.CreateAsync(invitation);
            else
                await matchRequestRepository.UpdateAsync(invitation);

            await notificationService.NotifyAsync(invitee.Id, "meeting_invite", "New meeting invitation",
                $"{match.Creator.FullName} invited you to '{match.Title ?? "a meeting"}' at '{match.Stadium.Name}' " +
                $"on {match.MatchTime:dd MMM yyyy, HH:mm} UTC.");

            var result = await matchRequestRepository.GetByIdAsync(invitation.Id);
            var resultDto = mapper.Map<GetMatchRequestDTOs>(result!); // запись только что создана
            return Response<GetMatchRequestDTOs>.Created(resultDto, "Invitation sent successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while inviting to match {MatchId}", matchId);
            return Response<GetMatchRequestDTOs>.Fail("Failed to send invitation.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> RespondToInvitationAsync(Guid invitationId, bool accept)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var invitation = await matchRequestRepository.GetByIdAsync(invitationId);
            if (invitation == null || invitation.Type != "invitation")
                return Response<bool>.Fail("Invitation not found.", HttpStatusCode.NotFound);

            if (invitation.UserId != userId)
                return Response<bool>.Fail("This invitation is not addressed to you.", HttpStatusCode.Forbidden);

            if (invitation.Status != "invited")
                return Response<bool>.Fail($"Invitation is already {invitation.Status}.", HttpStatusCode.BadRequest);

            var match = invitation.Match;
            if (accept)
            {
                if (match.Status != "open")
                    return Response<bool>.Fail($"Match is {match.Status}.", HttpStatusCode.BadRequest);

                var requests = await matchRequestRepository.GetByMatchIdAsync(match.Id);
                invitation.Team = MatchHelper.AssignTeam(match, requests);
                MatchHelper.AddPlayer(match);
            }

            invitation.Status = accept ? "accepted" : "declined";
            invitation.ResponsedAt = DateTime.UtcNow;
            invitation.User = null!;
            await matchRequestRepository.UpdateAsync(invitation); // сохраняет и изменения Match (CurrentPlayers)

            var userName = (await userRepository.GetByIdAsync(userId))?.FullName ?? "A player";
            await notificationService.NotifyAsync(match.CreatorId, "invitation_response",
                accept ? "Invitation accepted" : "Invitation declined",
                $"{userName} {(accept ? "accepted" : "declined")} your invitation to '{match.Title ?? match.Stadium.Name}'.");

            return Response<bool>.Success(true, accept ? "Invitation accepted." : "Invitation declined.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while responding to invitation {InvitationId}", invitationId);
            return Response<bool>.Fail("Failed to respond to invitation.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetMatchDTOs>> GetPublicMatchesAsync(MatchFilter filter)
    {
        try
        {
            filter.IsPublic = true;
            filter.Status ??= "open";
            filter.From ??= DateTime.UtcNow;
            filter.From = ScheduleHelper.ToUtc(filter.From.Value);
            if (filter.To != null) filter.To = ScheduleHelper.ToUtc(filter.To.Value);

            var result = await matchRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetMatchDTOs>>(result.Data ?? []);

            return PagedResponse<GetMatchDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Public matches retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting public matches");
            return PagedResponse<GetMatchDTOs>.Fail("Failed to retrieve public matches.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchRequestDTOs>> JoinPublicMatchAsync(Guid matchId)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetMatchRequestDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var match = await matchRepository.GetByIdAsync(matchId);
            if (match == null)
                return Response<GetMatchRequestDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            if (!match.IsPublic)
                return Response<GetMatchRequestDTOs>.Fail("This match is private. Ask the organizer for an invitation.", HttpStatusCode.Forbidden);

            if (match.CreatorId == userId)
                return Response<GetMatchRequestDTOs>.Fail("You are the organizer of this match.", HttpStatusCode.BadRequest);

            if (match.Status != "open")
                return Response<GetMatchRequestDTOs>.Fail($"Match is {match.Status}.", HttpStatusCode.BadRequest);

            if (match.MatchTime < DateTime.UtcNow)
                return Response<GetMatchRequestDTOs>.Fail("Match has already started.", HttpStatusCode.BadRequest);

            var existing = match.Requests.FirstOrDefault(r => r.UserId == userId);
            if (existing != null && existing.Status is "approved" or "accepted")
                return Response<GetMatchRequestDTOs>.Fail("You have already joined this match.", HttpStatusCode.Conflict);

            // Быстрое присоединение одним кликом — участие подтверждается сразу
            var request = new MatchRequest
            {
                Id = existing?.Id ?? Guid.NewGuid(),
                MatchId = matchId,
                UserId = userId,
                Type = "request",
                Status = "approved",
                Team = MatchHelper.AssignTeam(match, match.Requests),
                CreatedAt = existing?.CreatedAt ?? DateTime.UtcNow,
                ResponsedAt = DateTime.UtcNow
            };

            MatchHelper.AddPlayer(match);
            match.Requests = []; // сохраняем только саму встречу, без графа участников

            if (existing == null)
                await matchRequestRepository.CreateAsync(request);
            else
                await matchRequestRepository.UpdateAsync(request);

            await matchRepository.UpdateAsync(match);

            await notificationService.NotifyAsync(match.CreatorId, "invitation_response", "New participant",
                $"A new player joined your match '{match.Title ?? match.Stadium.Name}'.");

            var result = await matchRequestRepository.GetByIdAsync(request.Id);
            var resultDto = mapper.MapOrDefault<GetMatchRequestDTOs>(result);
            return Response<GetMatchRequestDTOs>.Success(resultDto, "You joined the match successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while joining match {MatchId}", matchId);
            return Response<GetMatchRequestDTOs>.Fail("Failed to join match.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchRequestDTOs>> SetParticipantRoleAsync(Guid matchId, Guid participantId, SetParticipantRoleDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            var match = await matchRepository.GetByIdAsync(matchId);
            if (match == null)
                return Response<GetMatchRequestDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            if (match.CreatorId != userId)
                return Response<GetMatchRequestDTOs>.Fail("Only the organizer can assign roles and teams.", HttpStatusCode.Forbidden);

            var participant = await matchRequestRepository.GetByIdAsync(participantId);
            if (participant == null || participant.MatchId != matchId || !MatchHelper.IsActiveParticipant(participant))
                return Response<GetMatchRequestDTOs>.Fail("Participant not found.", HttpStatusCode.NotFound);

            if (dto.Role != null) participant.Role = dto.Role;
            if (dto.Team != null) participant.Team = dto.Team;
            participant.Match = null!;
            participant.User = null!;

            await matchRequestRepository.UpdateAsync(participant);

            var result = await matchRequestRepository.GetByIdAsync(participantId);
            var resultDto = mapper.MapOrDefault<GetMatchRequestDTOs>(result);
            return Response<GetMatchRequestDTOs>.Success(resultDto, "Participant updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating participant {ParticipantId}", participantId);
            return Response<GetMatchRequestDTOs>.Fail("Failed to update participant.", HttpStatusCode.InternalServerError);
        }
    }
}
