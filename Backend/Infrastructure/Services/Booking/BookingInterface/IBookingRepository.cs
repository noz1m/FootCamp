using Domain.ApiResponse;
using Domain.Entities;
using Domain.Filter;

namespace Infrastructure.Bookings.Interfaces;

public interface IBookingRepository
{
    Task<PagedResponse<Booking>> GetAllAsync(BookingFilter filter);
    Task<Booking?> GetByIdAsync(Guid id);
    Task<List<Booking>> GetByUserIdAsync(string userId);
    Task<List<Booking>> GetByStadiumIdAsync(Guid stadiumId);
    Task<List<Booking>> GetByStatusAsync(string status);
    Task<List<Booking>> GetUpcomingByUserIdAsync(string userId);
    Task<List<Booking>> GetPastByUserIdAsync(string userId);
    Task<bool> IsStadiumAvailableAsync(Guid stadiumId, DateTime startTime, DateTime endTime, Guid? excludeBookingId = null);
    Task<List<Booking>> GetActiveByStadiumAndRangeAsync(Guid stadiumId, DateTime from, DateTime to);
    Task<List<Booking>> GetCompletedByUserAndStadiumAsync(string userId, Guid stadiumId);
    Task<int> CreateAsync(Booking booking);
    Task<int> UpdateAsync(Booking booking);
    Task<int> DeleteAsync(Booking booking);
}