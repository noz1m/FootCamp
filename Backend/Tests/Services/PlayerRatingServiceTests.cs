using Domain.Entities;
using Infrastructure.Helpers;
using Infrastructure.PlayerRatings.Interfaces;
using Infrastructure.PlayerRatings.Services;
using Infrastructure.Users.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace Tests.Services;

public class PlayerRatingServiceTests
{
    private readonly Mock<IPlayerRatingRepository> repository = new();
    private readonly Mock<IUserRepository> users = new();
    private readonly Dictionary<(string, string), PlayerRating> store = new();

    public PlayerRatingServiceTests()
    {
        repository.Setup(r => r.GetOrCreateAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync((string user, string game) =>
            {
                if (!store.TryGetValue((user, game), out var rating))
                    store[(user, game)] = rating = new PlayerRating { UserId = user, GameName = game, Rating = EloHelper.StartRating };
                return rating;
            });
    }

    private PlayerRatingService CreateService() =>
        new(repository.Object, users.Object, NullLogger<PlayerRatingService>.Instance);

    [Fact]
    public async Task ApplyMatchResult_UpdatesOverallAndGameRatings()
    {
        await CreateService().ApplyMatchResultAsync("a", "b", "a", "CS2");

        Assert.Equal(1016, store[("a", EloHelper.Overall)].Rating);
        Assert.Equal(984, store[("b", EloHelper.Overall)].Rating);
        Assert.Equal(1016, store[("a", "CS2")].Rating);
        Assert.Equal(1, store[("a", "CS2")].Wins);
        Assert.Equal(1, store[("b", "CS2")].Losses);
        repository.Verify(r => r.SaveChangesAsync(), Times.Once);
    }

    [Fact]
    public async Task ApplyMatchResult_WithoutGame_UpdatesOnlyOverall()
    {
        await CreateService().ApplyMatchResultAsync("a", "b", "b", null);

        Assert.Equal(2, store.Count);
        Assert.Equal(1016, store[("b", EloHelper.Overall)].Rating);
    }

    [Fact]
    public async Task ApplyMatchResult_Draw_CountsDrawForBoth()
    {
        await CreateService().ApplyMatchResultAsync("a", "b", null, null);

        Assert.Equal(1, store[("a", EloHelper.Overall)].Draws);
        Assert.Equal(1, store[("b", EloHelper.Overall)].Draws);
        Assert.Equal(EloHelper.StartRating, store[("a", EloHelper.Overall)].Rating);
    }

    [Fact]
    public async Task ApplyMatchResult_SeveralMatches_Accumulate()
    {
        var service = CreateService();
        for (var i = 0; i < 5; i++)
            await service.ApplyMatchResultAsync("a", "b", "a", "Dota 2");

        var a = store[("a", "Dota 2")];
        Assert.Equal(5, a.MatchesPlayed);
        Assert.True(a.Rating > 1060);
        Assert.Equal(2000, a.Rating + store[("b", "Dota 2")].Rating);
    }

    [Fact]
    public async Task GetPlayerRatings_NewPlayer_ReturnsStartingOverallRating()
    {
        users.Setup(u => u.GetByIdAsync("new")).ReturnsAsync(new ApplicationUser { Id = "new", FullName = "Newbie" });
        repository.Setup(r => r.GetByUserAsync("new")).ReturnsAsync([]);

        var result = await CreateService().GetPlayerRatingsAsync("new");

        var overall = Assert.Single(result.Data!);
        Assert.Equal(EloHelper.StartRating, overall.Rating);
        Assert.Equal("Bronze", overall.Rank);
        Assert.Equal("Newbie", overall.FullName);
    }

    [Fact]
    public async Task GetPlayerRatings_UnknownPlayer_ReturnsNotFound()
    {
        var result = await CreateService().GetPlayerRatingsAsync("ghost");

        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task GetRankings_NumbersPositionsAndDefaultsToOverall()
    {
        repository.Setup(r => r.GetTopAsync(EloHelper.Overall, 10)).ReturnsAsync(
        [
            new PlayerRating { UserId = "a", GameName = EloHelper.Overall, Rating = 1750, User = new ApplicationUser { FullName = "A" } },
            new PlayerRating { UserId = "b", GameName = EloHelper.Overall, Rating = 1320, User = new ApplicationUser { FullName = "B" } }
        ]);

        var result = await CreateService().GetRankingsAsync(null, 10);

        Assert.Equal([1, 2], result.Data!.Select(r => r.Position));
        Assert.Equal(["Diamond", "Gold"], result.Data!.Select(r => r.Rank));
    }
}
