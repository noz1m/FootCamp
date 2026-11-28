using Domain.Pagination;
using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.MatchRequestDTOs;
using Domain.Entities;
using Domain.Filter;
using Infrastructure.Helpers;
using Infrastructure.MatchRequests.Interfaces;
using Infrastructure.Matches.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.MatchRequests.Services;

public class MatchRequestService(
    IMatchRequestRepository matchRequestRepository,
    IMatchRepository matchRepository,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<MatchRequestService> logger,
    IMapper mapper) : IMatchRequestService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task<PagedResponse<GetMatchRequestDTOs>> PageAsync(MatchRequestFilter filter, string message)
    {
        var result = await matchRequestRepository.GetAllAsync(filter);
        var dto = mapper.Map<List<GetMatchRequestDTOs>>(result.Data ?? []);
        return PagedResponse<GetMatchRequestDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, message);
    }

    public async Task<PagedResponse<GetMatchRequestDTOs>> GetAllMatchRequestsAsync(MatchRequestFilter filter)
    {
        try
        {
            return await PageAsync(filter, "Match requests retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting all match requests");
            return PagedResponse<GetMatchRequestDTOs>.Fail("Failed to retrieve match requests.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchRequestDTOs>> GetMatchRequestByIdAsync(Guid id)
    {
        try
        {
            var matchRequest = await matchRequestRepository.GetByIdAsync(id);
            if (matchRequest == null)
                return Response<GetMatchRequestDTOs>.Fail("Match request not found.", HttpStatusCode.NotFound);

            var dto = mapper.Map<GetMatchRequestDTOs>(matchRequest);
            return Response<GetMatchRequestDTOs>.Success(dto, "Match request retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting match request with id: {Id}", id);
            return Response<GetMatchRequestDTOs>.Fail("Failed to retrieve match request.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetMatchRequestDTOs>> GetMyMatchRequestsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetMatchRequestDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new MatchRequestFilter { UserId = userId, PageNumber = page.PageNumber, PageSize = page.PageSize },
                "Your match requests retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user match requests");
            return PagedResponse<GetMatchRequestDTOs>.Fail("Failed to retrieve match requests.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<GetMatchRequestDTOs>>> GetMatchRequestsByMatchIdAsync(Guid matchId)
    {
        try
        {
            var requests = await matchRequestRepository.GetByMatchIdAsync(matchId);

            var dto = mapper.Map<List<GetMatchRequestDTOs>>(requests);
            return Response<List<GetMatchRequestDTOs>>.Success(dto, "Match requests retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting requests for match: {MatchId}", matchId);
            return Response<List<GetMatchRequestDTOs>>.Fail("Failed to retrieve match requests.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<List<GetMatchRequestDTOs>>> GetPendingRequestsAsync(Guid matchId)
    {
        try
        {
            var requests = await matchRequestRepository.GetPendingByMatchIdAsync(matchId);

            var dto = mapper.Map<List<GetMatchRequestDTOs>>(requests);
            return Response<List<GetMatchRequestDTOs>>.Success(dto, "Pending requests retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting pending requests for match: {MatchId}", matchId);
            return Response<List<GetMatchRequestDTOs>>.Fail("Failed to retrieve pending requests.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchRequestDTOs>> CreateMatchRequestAsync(CreateMatchRequestDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetMatchRequestDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var match = await matchRepository.GetByIdAsync(dto.MatchId);
            if (match == null)
                return Response<GetMatchRequestDTOs>.Fail("Match not found.", HttpStatusCode.NotFound);

            if (match.CreatorId == userId)
                return Response<GetMatchRequestDTOs>.Fail("You are the organizer of this match.", HttpStatusCode.BadRequest);

            if (match.Status != "open")
                return Response<GetMatchRequestDTOs>.Fail($"Match is {match.Status}.", HttpStatusCode.BadRequest);

            var hasRequested = await matchRequestRepository.HasUserRequestedAsync(userId, dto.MatchId);
            if (hasRequested)
                return Response<GetMatchRequestDTOs>.Fail("You have already requested to join this match.", HttpStatusCode.Conflict);

            var matchRequest = mapper.Map<MatchRequest>(dto);
            matchRequest.Id = Guid.NewGuid();
            matchRequest.UserId = userId;
            matchRequest.Type = "request";
            matchRequest.Status = "pending";
            matchRequest.CreatedAt = DateTime.UtcNow;

            await matchRequestRepository.CreateAsync(matchRequest);

            await notificationService.NotifyAsync(match.CreatorId, "invitation_response", "New join request",
                $"A player requested to join your match '{match.Title ?? match.Stadium.Name}'.");

            var result = await matchRequestRepository.GetByIdAsync(matchRequest.Id);
            var resultDto = mapper.MapOrDefault<GetMatchRequestDTOs>(result);

            return Response<GetMatchRequestDTOs>.Success(resultDto, "Match request created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating match request");
            return Response<GetMatchRequestDTOs>.Fail("Failed to create match request.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetMatchRequestDTOs>> UpdateMatchRequestAsync(Guid id, UpdateMatchRequestDTOs dto)
    {
        try
        {
            var matchRequest = await matchRequestRepository.GetByIdAsync(id);
            if (matchRequest == null)
                return Response<GetMatchRequestDTOs>.Fail("Match request not found.", HttpStatusCode.NotFound);

            var isAdmin = httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
            if (matchRequest.Match.CreatorId != GetCurrentUserId() && !isAdmin)
                return Response<GetMatchRequestDTOs>.Fail("Only the organizer can update this request. Use approve/reject endpoints.", HttpStatusCode.Forbidden);

            mapper.Map(dto, matchRequest);
            await matchRequestRepository.UpdateAsync(matchRequest);

            var result = await matchRequestRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetMatchRequestDTOs>(result);

            return Response<GetMatchRequestDTOs>.Success(resultDto, "Match request updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating match request with id: {Id}", id);
            return Response<GetMatchRequestDTOs>.Fail("Failed to update match request.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ApproveMatchRequestAsync(Guid id)
    {
        try
        {
            var matchRequest = await matchRequestRepository.GetByIdAsync(id);
            if (matchRequest == null)
                return Response<bool>.Fail("Match request not found.", HttpStatusCode.NotFound);

            if (matchRequest.Match.CreatorId != GetCurrentUserId())
                return Response<bool>.Fail("Only the organizer can approve requests.", HttpStatusCode.Forbidden);

            if (matchRequest.Status != "pending")
                return Response<bool>.Fail($"Request is already {matchRequest.Status}.", HttpStatusCode.BadRequest);

            if (matchRequest.Match.Status != "open")
                return Response<bool>.Fail($"Match is {matchRequest.Match.Status}.", HttpStatusCode.BadRequest);

            var requests = await matchRequestRepository.GetByMatchIdAsync(matchRequest.MatchId);
            matchRequest.Team = MatchHelper.AssignTeam(matchRequest.Match, requests);
            MatchHelper.AddPlayer(matchRequest.Match);

            matchRequest.Status = "approved";
            matchRequest.ResponsedAt = DateTime.UtcNow;
            matchRequest.User = null!;
            await matchRequestRepository.UpdateAsync(matchRequest); // сохраняет и CurrentPlayers встречи

            await notificationService.NotifyAsync(matchRequest.UserId, "invitation_response", "Request approved",
                $"Your request to join '{matchRequest.Match.Title ?? matchRequest.Match.Stadium.Name}' was approved.");

            return Response<bool>.Success(true, "Match request approved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while approving match request with id: {Id}", id);
            return Response<bool>.Fail("Failed to approve match request.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> RejectMatchRequestAsync(Guid id)
    {
        try
        {
            var matchRequest = await matchRequestRepository.GetByIdAsync(id);
            if (matchRequest == null)
                return Response<bool>.Fail("Match request not found.", HttpStatusCode.NotFound);

            if (matchRequest.Match.CreatorId != GetCurrentUserId())
                return Response<bool>.Fail("Only the organizer can reject requests.", HttpStatusCode.Forbidden);

            // Если участник уже был одобрен — освобождаем место
            if (MatchHelper.IsActiveParticipant(matchRequest))
                MatchHelper.RemovePlayer(matchRequest.Match);

            matchRequest.Status = "rejected";
            matchRequest.ResponsedAt = DateTime.UtcNow;
            matchRequest.User = null!;
            await matchRequestRepository.UpdateAsync(matchRequest);

            await notificationService.NotifyAsync(matchRequest.UserId, "invitation_response", "Request rejected",
                $"Your request to join '{matchRequest.Match.Title ?? matchRequest.Match.Stadium.Name}' was rejected.");

            return Response<bool>.Success(true, "Match request rejected successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while rejecting match request with id: {Id}", id);
            return Response<bool>.Fail("Failed to reject match request.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteMatchRequestAsync(Guid id)
    {
        try
        {
            var matchRequest = await matchRequestRepository.GetByIdAsync(id);
            if (matchRequest == null)
                return Response<bool>.Fail("Match request not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            if (matchRequest.UserId != userId)
                return Response<bool>.Fail("You are not authorized to delete this match request.", HttpStatusCode.Forbidden);

            // Участник покидает встречу — освобождаем место
            if (MatchHelper.IsActiveParticipant(matchRequest))
            {
                MatchHelper.RemovePlayer(matchRequest.Match);
                await matchRepository.UpdateAsync(matchRequest.Match);
            }

            matchRequest.Match = null!;
            matchRequest.User = null!;
            await matchRequestRepository.DeleteAsync(matchRequest);

            return Response<bool>.Success(true, "Match request deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting match request with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete match request.", HttpStatusCode.InternalServerError);
        }
    }
}