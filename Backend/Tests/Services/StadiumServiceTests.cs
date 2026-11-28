using Domain.DTOs.StadiumDTOs;
using Domain.Entities;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.RedisCache;
using Infrastructure.SportTypes.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Stadiums.Services;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Tests.TestSupport;

namespace Tests.Services;

public class StadiumServiceTests
{
    private const string OwnerId = "owner-1";

    private readonly Mock<IStadiumRepository> stadiums = new();
    private readonly Mock<ISportTypeRepository> sportTypes = new();
    private readonly Mock<INotificationService> notifications = new();
    private readonly Mock<IRedisCacheService> cache = new();

    private readonly Stadium stadium = new()
    {
        Id = Guid.NewGuid(), OwnerId = OwnerId, Name = "Arena", Description = "d", Address = "a", City = "c",
        PricePerHour = 100, IsActive = true, IsApproved = false
    };

    public StadiumServiceTests()
    {
        stadiums.Setup(r => r.GetByIdAsync(stadium.Id)).ReturnsAsync(stadium);
    }

    private StadiumService CreateService(string? userId, params string[] roles) => new(
        stadiums.Object, sportTypes.Object, notifications.Object, TestFactory.HttpContextFor(userId, roles),
        cache.Object, NullLogger<StadiumService>.Instance, TestFactory.Mapper);

    [Fact]
    public async Task GetById_Unapproved_HiddenFromRegularUser()
    {
        var result = await CreateService("user-1").GetStadiumByIdAsync(stadium.Id);

        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task GetById_Unapproved_HiddenFromAnonymous()
    {
        var result = await CreateService(null).GetStadiumByIdAsync(stadium.Id);

        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task GetById_Unapproved_VisibleToOwner()
    {
        var result = await CreateService(OwnerId, "Manager").GetStadiumByIdAsync(stadium.Id);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("Arena", result.Data!.Name);
    }

    [Fact]
    public async Task GetById_Unapproved_VisibleToAdmin()
    {
        var result = await CreateService("admin-1", "Admin").GetStadiumByIdAsync(stadium.Id);

        Assert.True(result.IsSuccess, result.Message);
    }

    [Fact]
    public async Task GetById_Deactivated_HiddenFromRegularUser()
    {
        stadium.IsApproved = true;
        stadium.IsActive = false;

        var result = await CreateService("user-1").GetStadiumByIdAsync(stadium.Id);

        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task GetById_ApprovedAndActive_VisibleToEveryone()
    {
        stadium.IsApproved = true;

        var result = await CreateService(null).GetStadiumByIdAsync(stadium.Id);

        Assert.True(result.IsSuccess, result.Message);
    }

    [Fact]
    public async Task GetById_CachedUnapproved_StillHiddenFromRegularUser()
    {
        // Раньше неодобренный стадион из кеша отдавался всем без проверки
        cache.Setup(c => c.GetAsync<GetStadiumDTOs>(It.IsAny<string>()))
            .ReturnsAsync(new GetStadiumDTOs { Id = stadium.Id, OwnerId = OwnerId, Name = "Arena", IsActive = true, IsApproved = false });

        var result = await CreateService("user-1").GetStadiumByIdAsync(stadium.Id);

        Assert.Equal(404, result.StatusCode);
        stadiums.Verify(r => r.GetByIdAsync(It.IsAny<Guid>()), Times.Never);
    }

    [Fact]
    public async Task GetById_Unknown_ReturnsNotFound()
    {
        var result = await CreateService("admin-1", "Admin").GetStadiumByIdAsync(Guid.NewGuid());

        Assert.Equal(404, result.StatusCode);
    }
}
