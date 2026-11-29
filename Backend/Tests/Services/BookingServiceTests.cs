using Domain.Filter;
using Domain.DTOs.BookingDTOs;
using Domain.Entities;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Bookings.Services;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.StadiumAmenities.Interfaces;
using Infrastructure.StadiumSchedules.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Workstations.Interfaces;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Tests.TestSupport;

namespace Tests.Services;

public class BookingServiceTests
{
    private const string UserId = "user-1";
    private const string OwnerId = "owner-1";

    private readonly Mock<IBookingRepository> bookings = new();
    private readonly Mock<IStadiumRepository> stadiums = new();
    private readonly Mock<IStadiumScheduleRepository> schedules = new();
    private readonly Mock<IBlockedTimeRepository> blockedTimes = new();
    private readonly Mock<IStadiumAmenityRepository> amenities = new();
    private readonly Mock<IWorkstationRepository> workstations = new();
    private readonly Mock<INotificationService> notifications = new();
    private readonly Mock<Infrastructure.PaymentGateway.IPaymentGateway> gateway = new();

    private readonly Stadium stadium = new()
    {
        Id = Guid.NewGuid(),
        OwnerId = OwnerId,
        Name = "Arena",
        Description = "Test stadium",
        Address = "Street 1",
        City = "Tashkent",
        PricePerHour = 100,
        IsActive = true,
        IsApproved = true,
        FreeCancellationHours = 24,
        RefundPercentage = 50
    };

    // Через 3 дня в 18:00 UTC — заведомо в будущем
    private static readonly DateTime Start = DateTime.SpecifyKind(DateTime.UtcNow.Date.AddDays(3).AddHours(18), DateTimeKind.Utc);

    private Booking? created;

    public BookingServiceTests()
    {
        stadiums.Setup(r => r.GetByIdAsync(stadium.Id)).ReturnsAsync(stadium);
        schedules.Setup(r => r.GetByStadiumIdAsync(stadium.Id)).ReturnsAsync([]);
        blockedTimes.Setup(r => r.GetOverlappingAsync(stadium.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<List<Guid>?>()))
            .ReturnsAsync([]);
        amenities.Setup(r => r.GetByIdsAsync(stadium.Id, It.IsAny<List<Guid>>())).ReturnsAsync([]);
        bookings.Setup(r => r.IsStadiumAvailableAsync(stadium.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>()))
            .ReturnsAsync(true);
        bookings.Setup(r => r.CreateAsync(It.IsAny<Booking>()))
            .Callback<Booking>(b => created = b)
            .ReturnsAsync(1);
        bookings.Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Guid id) => created?.Id == id ? created : null);
    }

    private BookingService CreateService(string? userId = UserId, params string[] roles) => new(
        bookings.Object, stadiums.Object, schedules.Object, blockedTimes.Object, amenities.Object,
        workstations.Object, gateway.Object, notifications.Object, TestFactory.HttpContextFor(userId, roles),
        NullLogger<BookingService>.Instance, TestFactory.Mapper, Infrastructure.Helpers.NoopVenueBookingLock.Instance);

    private CreateBookingDTOs Request(int hours = 2, decimal prepayment = 0, List<Guid>? amenityIds = null) => new()
    {
        StadiumId = stadium.Id,
        StartTime = Start,
        EndTime = Start.AddHours(hours),
        PrepaymentAmount = prepayment,
        AmenityIds = amenityIds ?? []
    };

    // ---------- Создание ----------

    [Fact]
    public async Task Create_ValidRequest_CalculatesPriceAndSavesPendingBooking()
    {
        var result = await CreateService().CreateBookingAsync(Request(hours: 2));

        Assert.True(result.IsSuccess, result.Message);
        Assert.NotNull(created);
        Assert.Equal(UserId, created.UserId);
        Assert.Equal("pending", created.Status);
        Assert.Equal("full_venue", created.BookingType);
        Assert.Equal(200m, created.TotalPrice);
    }

    [Fact]
    public async Task Create_AppliesDiscountAndAddsAmenities()
    {
        stadium.DiscountPercentage = 10;
        var ball = new StadiumAmenity { Id = Guid.NewGuid(), StadiumId = stadium.Id, AmenityType = "equipment_rental", AdditionalPrice = 20 };
        amenities.Setup(r => r.GetByIdsAsync(stadium.Id, It.Is<List<Guid>>(ids => ids.Contains(ball.Id))))
            .ReturnsAsync([ball]);

        var result = await CreateService().CreateBookingAsync(Request(hours: 2, amenityIds: [ball.Id, ball.Id]));

        Assert.True(result.IsSuccess, result.Message);
        // 2 ч × 100 = 200, −10% = 180, + 20 за мяч (дубль ID считается один раз)
        Assert.Equal(200m, created!.TotalPrice);
        Assert.Equal(20m, created.AmenitiesPrice);
        Assert.Single(created.BookingAmenities);
    }

    [Fact]
    public async Task Create_WithoutUser_ReturnsUnauthorized()
    {
        var result = await CreateService(userId: null).CreateBookingAsync(Request());

        Assert.Equal(401, result.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownStadium_ReturnsNotFound()
    {
        var dto = Request();
        dto.StadiumId = Guid.NewGuid();

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.Equal(404, result.StatusCode);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public async Task Create_InactiveOrUnapprovedStadium_IsRejected(bool isActive, bool isApproved)
    {
        stadium.IsActive = isActive;
        stadium.IsApproved = isApproved;

        var result = await CreateService().CreateBookingAsync(Request());

        Assert.Equal(400, result.StatusCode);
        bookings.Verify(r => r.CreateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task Create_InThePast_IsRejected()
    {
        var dto = Request();
        dto.StartTime = DateTime.UtcNow.AddHours(-3);
        dto.EndTime = DateTime.UtcNow.AddHours(-1);

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.Equal(400, result.StatusCode);
        Assert.Contains("past", result.Message);
    }

    [Fact]
    public async Task Create_EndBeforeStart_IsRejected()
    {
        var dto = Request();
        dto.EndTime = dto.StartTime.AddHours(-1);

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_ShorterThan30Minutes_IsRejected()
    {
        var dto = Request();
        dto.EndTime = dto.StartTime.AddMinutes(20);

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.Equal(400, result.StatusCode);
        Assert.Contains("30 minutes", result.Message);
    }

    [Fact]
    public async Task Create_OutsideWorkingHours_IsRejected()
    {
        schedules.Setup(r => r.GetByStadiumIdAsync(stadium.Id)).ReturnsAsync(
            Enumerable.Range(0, 7).Select(d => new StadiumSchedule
            {
                DayOfWeek = d,
                OpenTime = new TimeOnly(8, 0),
                CloseTime = new TimeOnly(12, 0)
            }).ToList());

        var result = await CreateService().CreateBookingAsync(Request());

        Assert.Equal(400, result.StatusCode);
        Assert.Contains("working hours", result.Message);
    }

    [Fact]
    public async Task Create_BlockedTime_ReturnsConflict()
    {
        blockedTimes.Setup(r => r.GetOverlappingAsync(stadium.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<List<Guid>?>()))
            .ReturnsAsync([new BlockedTime { Id = Guid.NewGuid(), StadiumId = stadium.Id }]);

        var result = await CreateService().CreateBookingAsync(Request());

        Assert.Equal(409, result.StatusCode);
        bookings.Verify(r => r.CreateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task Create_OverlappingBooking_ReturnsConflict()
    {
        bookings.Setup(r => r.IsStadiumAvailableAsync(stadium.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<Guid?>()))
            .ReturnsAsync(false);

        var result = await CreateService().CreateBookingAsync(Request());

        Assert.Equal(409, result.StatusCode);
    }

    [Fact]
    public async Task Create_PrepaymentAboveTotal_IsRejected()
    {
        var result = await CreateService().CreateBookingAsync(Request(hours: 1, prepayment: 500));

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_UnknownAmenity_IsRejected()
    {
        var result = await CreateService().CreateBookingAsync(Request(amenityIds: [Guid.NewGuid()]));

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Create_NotifiesUserAndOwner()
    {
        await CreateService().CreateBookingAsync(Request());

        notifications.Verify(n => n.NotifyAsync(UserId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
        notifications.Verify(n => n.NotifyAsync(OwnerId, It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    // ---------- Компьютерный клуб ----------

    [Fact]
    public async Task Create_SpecificPcs_PriceIsSumOfWorkstations()
    {
        stadium.VenueType = "computer_club";
        var pc1 = new PCWorkstation { Id = Guid.NewGuid(), ClubId = stadium.Id, WorkstationNumber = 1, WorkstationType = "standard", PricePerHour = 15 };
        var pc2 = new PCWorkstation { Id = Guid.NewGuid(), ClubId = stadium.Id, WorkstationNumber = 2, WorkstationType = "vip", PricePerHour = 25 };
        workstations.Setup(r => r.GetByIdsAsync(stadium.Id, It.IsAny<List<Guid>>())).ReturnsAsync([pc1, pc2]);
        bookings.Setup(r => r.GetActiveByStadiumAndRangeAsync(stadium.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([]);

        var dto = Request(hours: 3);
        dto.BookingType = "specific_pcs";
        dto.WorkstationIds = [pc1.Id, pc2.Id];

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(120m, created!.TotalPrice); // (15 + 25) × 3
        Assert.Equal(2, created.BookingPCs.Count);
    }

    [Fact]
    public async Task Create_SpecificPcs_AlreadyBookedPc_ReturnsConflict()
    {
        stadium.VenueType = "computer_club";
        var pc = new PCWorkstation { Id = Guid.NewGuid(), ClubId = stadium.Id, WorkstationNumber = 7, WorkstationType = "standard", PricePerHour = 15 };
        workstations.Setup(r => r.GetByIdsAsync(stadium.Id, It.IsAny<List<Guid>>())).ReturnsAsync([pc]);
        bookings.Setup(r => r.GetActiveByStadiumAndRangeAsync(stadium.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>()))
            .ReturnsAsync([new Booking
            {
                Id = Guid.NewGuid(),
                BookingType = "specific_pcs",
                Status = "confirmed",
                BookingPCs = [new BookingPC { Id = Guid.NewGuid(), WorkstationId = pc.Id }]
            }]);

        var dto = Request();
        dto.BookingType = "specific_pcs";
        dto.WorkstationIds = [pc.Id];

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.Equal(409, result.StatusCode);
        Assert.Contains("7", result.Message);
    }

    [Fact]
    public async Task Create_SpecificPcs_WithoutWorkstations_IsRejected()
    {
        stadium.VenueType = "computer_club";
        var dto = Request();
        dto.BookingType = "specific_pcs";

        var result = await CreateService().CreateBookingAsync(dto);

        Assert.Equal(400, result.StatusCode);
    }

    // ---------- Списки ----------

    [Fact]
    public async Task MyLists_UseCurrentUserAndDirection()
    {
        BookingFilter? last = null;
        bookings.Setup(r => r.GetAllAsync(It.IsAny<BookingFilter>()))
            .Callback<BookingFilter>(f => last = f)
            .ReturnsAsync(Domain.ApiResponse.PagedResponse<Booking>.Success([], 0, 1, 10));
        var service = CreateService();
        var page = new Domain.Pagination.ValidFilter { PageNumber = 3, PageSize = 7 };

        await service.GetMyBookingsAsync(page);
        Assert.Equal(UserId, last!.UserId);
        Assert.Equal((3, 7), (last.PageNumber, last.PageSize));

        await service.GetUpcomingBookingsAsync(page);
        Assert.NotNull(last!.From);
        Assert.True(last.SortAscending); // ближайшие первыми

        await service.GetPastBookingsAsync(page);
        Assert.NotNull(last!.To);
        Assert.False(last.SortAscending);
    }

    [Fact]
    public async Task StadiumBookings_ForStranger_IsForbidden()
    {
        var result = await CreateService("someone-else").GetBookingsByStadiumIdAsync(stadium.Id, new Domain.Pagination.ValidFilter());

        Assert.Equal(403, result.StatusCode);
    }

    // ---------- Отмена и возврат ----------

    private Booking ExistingBooking(double hoursUntilStart, string paymentStatus = "completed", string status = "confirmed")
    {
        var booking = new Booking
        {
            Id = Guid.NewGuid(),
            StadiumId = stadium.Id,
            Stadium = stadium,
            UserId = UserId,
            StartTime = DateTime.UtcNow.AddHours(hoursUntilStart),
            EndTime = DateTime.UtcNow.AddHours(hoursUntilStart + 2),
            TotalPrice = 200,
            Status = status,
            Payment = new Payment { Id = Guid.NewGuid(), Amount = 200, Status = paymentStatus, PaymentMethod = "card", UserId = UserId, TransactionId = "cs_paid" }
        };
        bookings.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);
        return booking;
    }

    [Fact]
    public async Task Cancel_ByUserInAdvance_RefundsOwnerPercentage()
    {
        var booking = ExistingBooking(hoursUntilStart: 48);

        var result = await CreateService().CancelBookingAsync(booking.Id, "changed plans");

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal("cancelled", booking.Status);
        Assert.Equal(100m, booking.RefundAmount); // 50% от 200
        Assert.Equal("refunded", booking.Payment!.Status);
        Assert.Equal("changed plans", booking.CancellationReason);
        bookings.Verify(r => r.UpdateAsync(booking), Times.Once);
        gateway.Verify(g => g.RefundAsync("cs_paid", 100m, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_RefundStoredWithGatewayRefundId()
    {
        gateway.Setup(g => g.RefundAsync("cs_paid", It.IsAny<decimal>(), It.IsAny<CancellationToken>())).ReturnsAsync("re_123");
        var booking = ExistingBooking(hoursUntilStart: 48);

        await CreateService().CancelBookingAsync(booking.Id, null);

        Assert.Equal("re_123", booking.Payment!.RefundTransactionId);
        Assert.Equal(100m, booking.Payment.RefundedAmount);
        Assert.NotNull(booking.Payment.RefundedAt);
    }

    [Fact]
    public async Task Cancel_GatewayRefundFails_BookingStaysActive()
    {
        gateway.Setup(g => g.RefundAsync(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("stripe down"));
        var booking = ExistingBooking(hoursUntilStart: 48);

        var result = await CreateService().CancelBookingAsync(booking.Id, null);

        Assert.Equal(502, result.StatusCode);
        Assert.Equal("confirmed", booking.Status);
        Assert.Equal("completed", booking.Payment!.Status);
        bookings.Verify(r => r.UpdateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task Cancel_TooLate_DoesNotCallGateway()
    {
        var booking = ExistingBooking(hoursUntilStart: 2);

        await CreateService().CancelBookingAsync(booking.Id, null);

        gateway.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Cancel_ByUserTooLate_NoRefund()
    {
        var booking = ExistingBooking(hoursUntilStart: 2);

        var result = await CreateService().CancelBookingAsync(booking.Id, null);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(0m, booking.RefundAmount);
        Assert.Equal("completed", booking.Payment!.Status);
    }

    [Fact]
    public async Task Cancel_ByOwner_RefundsFullAmountEvenLate()
    {
        var booking = ExistingBooking(hoursUntilStart: 1);

        var result = await CreateService(OwnerId, "Manager").CancelBookingAsync(booking.Id, "maintenance");

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(200m, booking.RefundAmount);
        notifications.Verify(n => n.NotifyAsync(UserId, "booking_cancelled", It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task Cancel_ByAdmin_RefundsFullAmount()
    {
        var booking = ExistingBooking(hoursUntilStart: 1);

        var result = await CreateService("admin-1", "Admin").CancelBookingAsync(booking.Id, null);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(200m, booking.RefundAmount);
    }

    [Fact]
    public async Task Cancel_UnpaidBooking_NoRefund()
    {
        var booking = ExistingBooking(hoursUntilStart: 48, paymentStatus: "pending", status: "pending");

        var result = await CreateService().CancelBookingAsync(booking.Id, null);

        Assert.True(result.IsSuccess, result.Message);
        Assert.Equal(0m, booking.RefundAmount);
    }

    [Fact]
    public async Task Cancel_ByStranger_IsForbidden()
    {
        var booking = ExistingBooking(hoursUntilStart: 48);

        var result = await CreateService("someone-else").CancelBookingAsync(booking.Id, null);

        Assert.Equal(403, result.StatusCode);
        Assert.Equal("confirmed", booking.Status);
        bookings.Verify(r => r.UpdateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Theory]
    [InlineData("cancelled")]
    [InlineData("completed")]
    public async Task Cancel_AlreadyFinished_IsRejected(string status)
    {
        var booking = ExistingBooking(hoursUntilStart: 48, status: status);

        var result = await CreateService().CancelBookingAsync(booking.Id, null);

        Assert.Equal(400, result.StatusCode);
    }

    [Fact]
    public async Task Cancel_UnknownBooking_ReturnsNotFound()
    {
        var result = await CreateService().CancelBookingAsync(Guid.NewGuid(), null);

        Assert.Equal(404, result.StatusCode);
    }
}
