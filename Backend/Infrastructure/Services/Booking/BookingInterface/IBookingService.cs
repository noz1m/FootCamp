using Domain.Pagination;
using Domain.ApiResponse;
using Domain.DTOs.BookingDTOs;
using Domain.Filter;

namespace Infrastructure.Bookings.Interfaces;

public interface IBookingService
{
    Task<PagedResponse<GetBookingDTOs>> GetAllBookingsAsync(BookingFilter filter);
    Task<Response<GetBookingDTOs>> GetBookingByIdAsync(Guid id);
    Task<PagedResponse<GetBookingDTOs>> GetMyBookingsAsync(ValidFilter page);
    Task<PagedResponse<GetBookingDTOs>> GetBookingsByStadiumIdAsync(Guid stadiumId, ValidFilter page);
    Task<PagedResponse<GetBookingDTOs>> GetBookingsByStatusAsync(string status, ValidFilter page);
    Task<PagedResponse<GetBookingDTOs>> GetUpcomingBookingsAsync(ValidFilter page);
    Task<PagedResponse<GetBookingDTOs>> GetPastBookingsAsync(ValidFilter page);
    Task<Response<GetBookingDTOs>> CreateBookingAsync(CreateBookingDTOs dto);
    Task<Response<GetBookingDTOs>> UpdateBookingAsync(Guid id, UpdateBookingDTOs dto);
    Task<PagedResponse<GetBookingDTOs>> GetStadiumBookingsAsync(Guid stadiumId, BookingFilter filter); // календарь броней владельца
    Task<Response<bool>> CancelBookingAsync(Guid id, string? reason);
    Task<Response<bool>> ConfirmBookingAsync(Guid id); // подтверждение владельцем
    Task<Response<bool>> DeleteBookingAsync(Guid id);
    Task<Response<bool>> CheckAvailabilityAsync(Guid stadiumId, DateTime startTime, DateTime endTime);
}