using Domain.DTOs.BookingDTOs;
using Domain.DTOs.MatchDTOs;
using Domain.DTOs.StadiumDTOs;
using Domain.DTOs.WorkstationDTOs;
using Domain.Entities;
using Tests.TestSupport;

namespace Tests.Mapping;

// Регрессия: при AutoMapper PUT с частью полей обнулял остальные (цена → 0, IsActive → false, время брони → 0001-01-01)
public class PartialUpdateTests
{
    [Fact]
    public void Stadium_UpdateOnlyName_KeepsEverythingElse()
    {
        var stadium = new Stadium
        {
            Name = "Old", Description = "d", Address = "a", City = "Tashkent",
            PricePerHour = 150, Capacity = 22, Latitude = 41.3, Longitude = 69.2, IsActive = true,
            DiscountPercentage = 10, FreeCancellationHours = 12, RefundPercentage = 80
        };

        TestFactory.Mapper.Map(new UpdateStadiumDTOs { Name = "New" }, stadium);

        Assert.Equal("New", stadium.Name);
        Assert.Equal(150, stadium.PricePerHour);
        Assert.Equal(22, stadium.Capacity);
        Assert.Equal(41.3, stadium.Latitude);
        Assert.Equal(69.2, stadium.Longitude);
        Assert.True(stadium.IsActive);
        Assert.Equal(10, stadium.DiscountPercentage);
        Assert.Equal(12, stadium.FreeCancellationHours);
        Assert.Equal(80, stadium.RefundPercentage);
        Assert.Equal("Tashkent", stadium.City);
    }

    [Fact]
    public void Stadium_ExplicitZeroAndFalse_AreApplied()
    {
        var stadium = new Stadium { Name = "n", Description = "d", Address = "a", City = "c", DiscountPercentage = 10, IsActive = true };

        TestFactory.Mapper.Map(new UpdateStadiumDTOs { DiscountPercentage = 0, IsActive = false }, stadium);

        Assert.Equal(0, stadium.DiscountPercentage);
        Assert.False(stadium.IsActive);
    }

    [Fact]
    public void Workstation_UpdateOnlyPrice_StaysAvailableAndInPlace()
    {
        var pc = new PCWorkstation { WorkstationNumber = 7, WorkstationType = "vip", PricePerHour = 30, IsAvailable = true, PositionX = 10, PositionY = 20 };

        TestFactory.Mapper.Map(new UpdateWorkstationDTOs { PricePerHour = 35 }, pc);

        Assert.Equal(35, pc.PricePerHour);
        Assert.Equal(7, pc.WorkstationNumber);
        Assert.True(pc.IsAvailable);
        Assert.Equal((10, 20), (pc.PositionX, pc.PositionY));
    }

    [Fact]
    public void Booking_UpdateWithoutTimes_KeepsTimes()
    {
        var start = new DateTime(2026, 12, 10, 18, 0, 0, DateTimeKind.Utc);
        var booking = new Booking { StartTime = start, EndTime = start.AddHours(2), PrepaymentAmount = 50, Status = "pending" };

        TestFactory.Mapper.Map(new UpdateBookingDTOs(), booking);

        Assert.Equal(start, booking.StartTime);
        Assert.Equal(start.AddHours(2), booking.EndTime);
        Assert.Equal(50, booking.PrepaymentAmount);
    }

    [Fact]
    public void Match_UpdateOnlyTitle_KeepsTimeAndCapacity()
    {
        var time = new DateTime(2026, 12, 10, 18, 0, 0, DateTimeKind.Utc);
        var match = new Match { Title = "Old", MatchTime = time, MaxPlayers = 10, PricePerPlayer = 5, IsPublic = true, Status = "open" };

        TestFactory.Mapper.Map(new UpdateMatchDTOs { Title = "New" }, match);

        Assert.Equal("New", match.Title);
        Assert.Equal(time, match.MatchTime);
        Assert.Equal(10, match.MaxPlayers);
        Assert.Equal(5, match.PricePerPlayer);
        Assert.True(match.IsPublic);
    }
}
