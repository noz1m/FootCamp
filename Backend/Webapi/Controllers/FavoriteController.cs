using Domain.Pagination;
using Infrastructure.Favorites.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api")]
[Authorize]
public class FavoriteController(
    IFavoriteService favoriteService,
    ILogger<FavoriteController> logger) : ControllerBase
{
    [HttpGet("favorites/my")]
    public async Task<IActionResult> GetMyFavorites([FromQuery] ValidFilter page)
    {
        logger.LogInformation("Getting favorites for current user");
        var result = await favoriteService.GetMyFavoritesAsync(page);
        return StatusCode(result.StatusCode, result);
    }

    [HttpPost("stadiums/{stadiumId:guid}/favorite")]
    public async Task<IActionResult> Add(Guid stadiumId)
    {
        logger.LogInformation("Adding stadium {StadiumId} to favorites", stadiumId);
        var result = await favoriteService.AddToFavoritesAsync(stadiumId);
        return StatusCode(result.StatusCode, result);
    }

    [HttpDelete("stadiums/{stadiumId:guid}/favorite")]
    public async Task<IActionResult> Remove(Guid stadiumId)
    {
        logger.LogInformation("Removing stadium {StadiumId} from favorites", stadiumId);
        var result = await favoriteService.RemoveFromFavoritesAsync(stadiumId);
        return StatusCode(result.StatusCode, result);
    }
}
