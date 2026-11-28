using Domain.DTOs.PlayerDTOs;
using Infrastructure.Helpers;

namespace Tests.Helpers;

public class EloHelperTests
{
    [Fact]
    public void EqualRatings_WinGivesHalfOfK()
    {
        var (a, b) = EloHelper.Calculate(1000, 1000, 1);

        Assert.Equal(1016, a);
        Assert.Equal(984, b);
    }

    [Fact]
    public void Draw_BetweenEqualPlayers_ChangesNothing()
    {
        Assert.Equal((1200, 1200), EloHelper.Calculate(1200, 1200, 0.5));
    }

    [Fact]
    public void Upset_GivesMorePointsThanExpectedWin()
    {
        var (underdogWin, _) = EloHelper.Calculate(1000, 1400, 1);
        var (favouriteWin, _) = EloHelper.Calculate(1400, 1000, 1);

        Assert.True(underdogWin - 1000 > favouriteWin - 1400);
    }

    [Theory]
    [InlineData(1000, 1400, 1)]
    [InlineData(1500, 1100, 0)]
    [InlineData(1234, 1321, 0.5)]
    public void TotalRatingIsPreserved(int a, int b, double score)
    {
        var (newA, newB) = EloHelper.Calculate(a, b, score);

        Assert.Equal(a + b, newA + newB);
    }

    [Fact]
    public void ExpectedScore_IsSymmetric()
    {
        Assert.Equal(1.0, EloHelper.ExpectedScore(1300, 1100) + EloHelper.ExpectedScore(1100, 1300), 6);
    }

    [Theory]
    [InlineData(800, "Bronze")]
    [InlineData(1099, "Bronze")]
    [InlineData(1100, "Silver")]
    [InlineData(1300, "Gold")]
    [InlineData(1500, "Platinum")]
    [InlineData(1700, "Diamond")]
    [InlineData(2500, "Diamond")]
    public void GetRank_UsesThresholds(int rating, string rank)
    {
        Assert.Equal(rank, EloHelper.GetRank(rating));
    }

    [Theory]
    [InlineData(20, 10, 5, 2.5)]
    [InlineData(10, 0, 2, 12)]   // без смертей делим на 1
    [InlineData(0, 5, 0, 0)]
    [InlineData(7, 3, 0, 2.33)]
    public void Kda_IsKillsPlusAssistsOverDeaths(int k, int d, int a, double expected)
    {
        Assert.Equal(expected, EloHelper.Kda(k, d, a));
    }
}

public class AchievementHelperTests
{
    private static PlayerStatsDTOs Stats() => new()
    {
        UserId = "u1",
        FullName = "Player",
        Rank = "Bronze",
        EloRating = EloHelper.StartRating
    };

    private static AchievementDTOs Find(List<AchievementDTOs> list, string code) => list.Single(a => a.Code == code);

    [Fact]
    public void NewPlayer_HasNoAchievements()
    {
        var achievements = AchievementHelper.Evaluate(Stats());

        Assert.NotEmpty(achievements);
        Assert.DoesNotContain(achievements, a => a.IsEarned);
    }

    [Fact]
    public void FirstWin_IsEarnedAfterOneWin_AndVeteranShowsProgress()
    {
        var stats = Stats();
        stats.Wins = 3;

        var achievements = AchievementHelper.Evaluate(stats);

        Assert.True(Find(achievements, "first_win").IsEarned);
        var veteran = Find(achievements, "wins_10");
        Assert.False(veteran.IsEarned);
        Assert.Equal(3, veteran.Progress);
        Assert.Equal(10, veteran.Target);
    }

    [Fact]
    public void Progress_IsCappedAtTarget()
    {
        var stats = Stats();
        stats.Wins = 500;

        Assert.Equal(1, Find(AchievementHelper.Evaluate(stats), "first_win").Progress);
    }

    [Fact]
    public void Sharpshooter_RequiresEnoughMatchesWithKda()
    {
        var stats = Stats();
        stats.AverageKda = 3.1;
        stats.KdaMatches = 2;

        Assert.False(Find(AchievementHelper.Evaluate(stats), "sharpshooter").IsEarned);

        stats.KdaMatches = 5;
        Assert.True(Find(AchievementHelper.Evaluate(stats), "sharpshooter").IsEarned);
    }

    [Fact]
    public void RankAchievements_FollowElo()
    {
        var stats = Stats();
        stats.EloRating = 1450;

        var achievements = AchievementHelper.Evaluate(stats);

        Assert.True(Find(achievements, "gold_rank").IsEarned);
        Assert.False(Find(achievements, "diamond_rank").IsEarned);
    }

    [Fact]
    public void Champion_EarnedForTournamentWin()
    {
        var stats = Stats();
        stats.TournamentsWon = 1;

        Assert.True(Find(AchievementHelper.Evaluate(stats), "champion").IsEarned);
    }
}

public class StreamHelperTests
{
    [Theory]
    [InlineData("https://www.twitch.tv/somechannel", true)]
    [InlineData("https://twitch.tv/somechannel", true)]
    [InlineData("https://www.youtube.com/watch?v=abc123", true)]
    [InlineData("https://youtu.be/abc123", true)]
    [InlineData("http://www.twitch.tv/somechannel", false)]  // только https
    [InlineData("https://www.twitch.tv/", false)]            // нет канала
    [InlineData("https://evil.com/twitch.tv/x", false)]
    [InlineData("https://twitch.tv.evil.com/x", false)]
    [InlineData("javascript:alert(1)", false)]
    [InlineData("not a url", false)]
    [InlineData(null, false)]
    public void IsValidStreamUrl_AllowsOnlyTwitchAndYoutube(string? url, bool expected)
    {
        Assert.Equal(expected, StreamHelper.IsValidStreamUrl(url));
    }

    [Theory]
    [InlineData("https://www.twitch.tv/x", "Twitch")]
    [InlineData("https://youtu.be/x", "YouTube")]
    public void GetPlatform_DetectsPlatform(string url, string platform)
    {
        Assert.Equal(platform, StreamHelper.GetPlatform(url));
    }

    [Fact]
    public void GenerateQrPng_ReturnsPngImage()
    {
        var png = StreamHelper.GenerateQrPng("https://www.twitch.tv/somechannel");

        // сигнатура PNG: 89 50 4E 47
        Assert.True(png.Length > 100);
        Assert.Equal([0x89, 0x50, 0x4E, 0x47], png.Take(4).ToArray());
    }
}
