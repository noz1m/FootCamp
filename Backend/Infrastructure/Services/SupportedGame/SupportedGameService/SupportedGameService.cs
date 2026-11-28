using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.SupportedGameDTOs;
using Domain.Entities;
using Infrastructure.RedisCache;
using Infrastructure.RedisCache.RedisCacheService;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.SupportedGames.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.SupportedGames.Services;

public class SupportedGameService(
    Infrastructure.Storage.IFileStorage fileStorage,
    ISupportedGameRepository gameRepository,
    IStadiumRepository stadiumRepository,
    IHttpContextAccessor httpContextAccessor,
    IRedisCacheService cache,
    ILogger<SupportedGameService> logger,
    IMapper mapper) : ISupportedGameService
{

    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private async Task<(string? Error, HttpStatusCode Status)> CheckClubOwnerAsync(Guid clubId)
    {
        var userId = GetCurrentUserId();
        if (string.IsNullOrEmpty(userId))
            return ("User not found in claims.", HttpStatusCode.Unauthorized);

        var club = await stadiumRepository.GetByIdAsync(clubId);
        if (club == null || club.VenueType != "computer_club")
            return ("Computer club not found.", HttpStatusCode.NotFound);

        if (club.OwnerId != userId)
            return ("You are not authorized to manage this club.", HttpStatusCode.Forbidden);

        return (null, HttpStatusCode.OK);
    }

    public async Task<Response<List<GetSupportedGameDTOs>>> GetGamesAsync(Guid clubId)
    {
        try
        {
            var games = await gameRepository.GetByClubIdAsync(clubId);
            var dto = mapper.Map<List<GetSupportedGameDTOs>>(games);
            return Response<List<GetSupportedGameDTOs>>.Success(dto, "Games retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting games for club: {ClubId}", clubId);
            return Response<List<GetSupportedGameDTOs>>.Fail("Failed to retrieve games.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetSupportedGameDTOs>> AddGameAsync(Guid clubId, CreateSupportedGameDTOs dto)
    {
        try
        {
            var (error, status) = await CheckClubOwnerAsync(clubId);
            if (error != null)
                return Response<GetSupportedGameDTOs>.Fail(error, status);

            var existing = await gameRepository.GetByNameAsync(clubId, dto.GameName);
            if (existing != null)
                return Response<GetSupportedGameDTOs>.Fail("This game is already added to the club.", HttpStatusCode.Conflict);

            var game = mapper.Map<SupportedGame>(dto);
            game.Id = Guid.NewGuid();
            game.ClubId = clubId;
            game.CreatedAt = DateTime.UtcNow;

            await gameRepository.CreateAsync(game);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            var resultDto = mapper.Map<GetSupportedGameDTOs>(game);
            return Response<GetSupportedGameDTOs>.Created(resultDto, "Game added successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while adding game to club: {ClubId}", clubId);
            return Response<GetSupportedGameDTOs>.Fail("Failed to add game.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetSupportedGameDTOs>> UpdateGameAsync(Guid clubId, Guid gameId, CreateSupportedGameDTOs dto)
    {
        try
        {
            var (error, status) = await CheckClubOwnerAsync(clubId);
            if (error != null)
                return Response<GetSupportedGameDTOs>.Fail(error, status);

            var game = await gameRepository.GetByIdAsync(gameId);
            if (game == null || game.ClubId != clubId)
                return Response<GetSupportedGameDTOs>.Fail("Game not found.", HttpStatusCode.NotFound);

            var existing = await gameRepository.GetByNameAsync(clubId, dto.GameName);
            if (existing != null && existing.Id != gameId)
                return Response<GetSupportedGameDTOs>.Fail("This game is already added to the club.", HttpStatusCode.Conflict);

            game.GameName = dto.GameName;
            game.GameIcon = dto.GameIcon ?? game.GameIcon;
            game.IsInstalled = dto.IsInstalled;

            await gameRepository.UpdateAsync(game);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            var resultDto = mapper.Map<GetSupportedGameDTOs>(game);
            return Response<GetSupportedGameDTOs>.Success(resultDto, "Game updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating game {GameId}", gameId);
            return Response<GetSupportedGameDTOs>.Fail("Failed to update game.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetSupportedGameDTOs>> UploadGameIconAsync(Guid clubId, Guid gameId, IFormFile file)
    {
        try
        {
            var (error, status) = await CheckClubOwnerAsync(clubId);
            if (error != null)
                return Response<GetSupportedGameDTOs>.Fail(error, status);

            var game = await gameRepository.GetByIdAsync(gameId);
            if (game == null || game.ClubId != clubId)
                return Response<GetSupportedGameDTOs>.Fail("Game not found.", HttpStatusCode.NotFound);

            // SVG не принимаем: может содержать скрипт (XSS)
            var (extension, validationError) = await Infrastructure.Helpers.UploadValidator.ValidateAsync(file, Infrastructure.Helpers.UploadKind.Image);
            if (validationError != null)
                return Response<GetSupportedGameDTOs>.Fail(validationError, HttpStatusCode.BadRequest);

            string url;
            await using (var stream = file.OpenReadStream())
                url = await fileStorage.SaveAsync(stream, "games", extension!);

            var oldIcon = game.GameIcon;
            game.GameIcon = url;
            await gameRepository.UpdateAsync(game);
            await fileStorage.DeleteAsync(oldIcon);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            var resultDto = mapper.Map<GetSupportedGameDTOs>(game);
            return Response<GetSupportedGameDTOs>.Success(resultDto, "Game icon uploaded successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while uploading icon for game {GameId}", gameId);
            return Response<GetSupportedGameDTOs>.Fail("Failed to upload game icon.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteGameAsync(Guid clubId, Guid gameId)
    {
        try
        {
            var (error, status) = await CheckClubOwnerAsync(clubId);
            if (error != null)
                return Response<bool>.Fail(error, status);

            var game = await gameRepository.GetByIdAsync(gameId);
            if (game == null || game.ClubId != clubId)
                return Response<bool>.Fail("Game not found.", HttpStatusCode.NotFound);

            await gameRepository.DeleteAsync(game);
            await cache.RemoveAsync(CacheKeys.StadiumById(clubId));

            return Response<bool>.Success(true, "Game removed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting game {GameId}", gameId);
            return Response<bool>.Fail("Failed to remove game.", HttpStatusCode.InternalServerError);
        }
    }
}
