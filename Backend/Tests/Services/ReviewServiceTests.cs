using Domain.DTOs.ReviewDTOs;
using Domain.Entities;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.RedisCache;
using Infrastructure.Reviews.Interfaces;
using Infrastructure.Reviews.Services;
using Infrastructure.Stadiums.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Tests.TestSupport;

namespace Tests.Services;

public class ReviewServiceTests
{
    private const string UserId = "user-1";
    private const string OwnerId = "owner-1";

    private readonly Mock<IReviewRepository> reviews = new();
    private readonly Mock<IBookingRepository> bookings = new();
    private readonly Mock<IStadiumRepository> stadiums = new();
    private readonly Mock<INotificationService> notifications = new();
    private readonly Mock<IRedisCacheService> cache = new();

    private readonly Stadium stadium = new()
    {
        Id = Guid.NewGuid(), OwnerId = OwnerId, Name = "Arena", Description = "d", Address = "a", City = "c"
    };

    private readonly Booking completed;
    private Review? created;

    public ReviewServiceTests()
    {
        completed = new Booking { Id = Guid.NewGuid(), StadiumId = stadium.Id, UserId = UserId, Status = "completed" };

        stadiums.Setup(r => r.GetByIdAsync(stadium.Id)).ReturnsAsync(stadium);
        bookings.Setup(r => r.GetCompletedByUserAndStadiumAsync(UserId, stadium.Id)).ReturnsAsync([completed]);
        reviews.Setup(r => r.CreateAsync(It.IsAny<Review>()))
            .Callback<Review>(r => created = r)
            .ReturnsAsync(1);
        reviews.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => created?.Id == id ? created : null);
    }

    private ReviewService CreateService(string? userId = UserId) => new(
        Mock.Of<Infrastructure.Storage.IFileStorage>(), reviews.Object, bookings.Object, stadiums.Object, notifications.Object,
        TestFactory.HttpContextFor(userId), cache.Object, NullLogger<ReviewService>.Instance, TestFactory.Mapper);

    private CreateReviewDTOs Review(Guid? bookingId = null) => new()
    {
        StadiumId = stadium.Id,
        BookingId = bookingId,
        Rating = 5,
        Comment = "Great field"
    };

    [Fact]
    public async Task Create_AfterCompletedBooking_SavesReviewAndNotifiesOwner()
    {
        var result = await CreateService().CreateReviewAsync(Review());

        Assert.True(result.IsSuccess, result.Message);
        Assert.NotNull(created);
        Assert.Equal(UserId, created.UserId);
        Assert.Equal(completed.Id, created.BookingId);
        Assert.Equal(5, created.Rating);
        notifications.Verify(n => n.NotifyAsync(OwnerId, "review_received", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Create_WithoutCompletedBooking_IsRejected()
    {
        bookings.Setup(r => r.GetCompletedByUserAndStadiumAsync(UserId, stadium.Id)).ReturnsAsync([]);

        var result = await CreateService().CreateReviewAsync(Review());

        Assert.Equal(400, result.StatusCode);
        reviews.Verify(r => r.CreateAsync(It.IsAny<Review>()), Times.Never);
    }

    [Fact]
    public async Task Create_SecondReviewForSameStadium_ReturnsConflict()
    {
        reviews.Setup(r => r.HasUserReviewedStadiumAsync(UserId, stadium.Id)).ReturnsAsync(true);

        var result = await CreateService().CreateReviewAsync(Review());

        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task Create_ForBookingThatIsNotCompleted_IsRejected()
    {
        var result = await CreateService().CreateReviewAsync(Review(bookingId: Guid.NewGuid()));

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_BookingAlreadyReviewed_ReturnsConflict()
    {
        reviews.Setup(r => r.IsBookingReviewedAsync(completed.Id)).ReturnsAsync(true);

        var result = await CreateService().CreateReviewAsync(Review(completed.Id));

        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownStadium_ReturnsNotFound()
    {
        var dto = Review();
        dto.StadiumId = Guid.NewGuid();

        var result = await CreateService().CreateReviewAsync(dto);

        Assert.Equal(404, result.StatusCode);
    }

    [Fact]
    public async Task Create_Anonymous_ReturnsUnauthorized()
    {
        var result = await CreateService(userId: null).CreateReviewAsync(Review());

        Assert.Equal(401, result.StatusCode);
    }
}
