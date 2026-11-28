using Domain.ApiResponse;
using Domain.DTOs.SupportedGameDTOs;
using Microsoft.AspNetCore.Http;

namespace Infrastructure.SupportedGames.Interfaces;

public interface ISupportedGameService
{
    Task<Response<List<GetSupportedGameDTOs>>> GetGamesAsync(Guid clubId);
    Task<Response<GetSupportedGameDTOs>> AddGameAsync(Guid clubId, CreateSupportedGameDTOs dto);
    Task<Response<GetSupportedGameDTOs>> UpdateGameAsync(Guid clubId, Guid gameId, CreateSupportedGameDTOs dto);
    Task<Response<GetSupportedGameDTOs>> UploadGameIconAsync(Guid clubId, Guid gameId, IFormFile file);
    Task<Response<bool>> DeleteGameAsync(Guid clubId, Guid gameId);
}
