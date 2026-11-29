using System.Net;
using System.Security.Claims;
using Infrastructure.Mapping;
using MapsterMapper;
using Domain.ApiResponse;
using Domain.DTOs.BookingDTOs;
using Domain.Entities;
using Domain.Filter;
using Domain.Pagination;
using Infrastructure.BlockedTimes.Interfaces;
using Infrastructure.Bookings.Interfaces;
using Infrastructure.Helpers;
using Infrastructure.Notifications.Interfaces;
using Infrastructure.PaymentGateway;
using Infrastructure.StadiumAmenities.Interfaces;
using Infrastructure.StadiumSchedules.Interfaces;
using Infrastructure.Stadiums.Interfaces;
using Infrastructure.Workstations.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Bookings.Services;

public class BookingService(
    IBookingRepository bookingRepository,
    IStadiumRepository stadiumRepository,
    IStadiumScheduleRepository scheduleRepository,
    IBlockedTimeRepository blockedTimeRepository,
    IStadiumAmenityRepository amenityRepository,
    IWorkstationRepository workstationRepository,
    IPaymentGateway paymentGateway,
    INotificationService notificationService,
    IHttpContextAccessor httpContextAccessor,
    ILogger<BookingService> logger,
    IMapper mapper,
    IVenueBookingLock venueLock) : IBookingService
{
    private string? GetCurrentUserId()
    {
        return httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private bool IsAdmin()
    {
        return httpContextAccessor.HttpContext?.User?.IsInRole("Admin") ?? false;
    }

    // Постраничная выборка: Skip/Take выполняются в БД
    private async Task<PagedResponse<GetBookingDTOs>> PageAsync(BookingFilter filter, string message)
    {
        var result = await bookingRepository.GetAllAsync(filter);
        var dto = mapper.Map<List<GetBookingDTOs>>(result.Data ?? []);
        return PagedResponse<GetBookingDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize, message);
    }

    // Все бронирования (админ) — с фильтрами по пользователю, стадиону, статусу и датам
    public async Task<PagedResponse<GetBookingDTOs>> GetAllBookingsAsync(BookingFilter filter)
    {
        try
        {
            if (filter.From != null) filter.From = ScheduleHelper.ToUtc(filter.From.Value);
            if (filter.To != null) filter.To = ScheduleHelper.ToUtc(filter.To.Value);
            return await PageAsync(filter, "Bookings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting all bookings");
            return PagedResponse<GetBookingDTOs>.Fail("Failed to retrieve bookings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetBookingDTOs>> GetBookingByIdAsync(Guid id)
    {
        try
        {
            var booking = await bookingRepository.GetByIdAsync(id);
            if (booking == null)
                return Response<GetBookingDTOs>.Fail("Booking not found.", HttpStatusCode.NotFound);

            // Бронь видят: автор, владелец стадиона и админ
            var userId = GetCurrentUserId();
            if (booking.UserId != userId && booking.Stadium.OwnerId != userId && !IsAdmin())
                return Response<GetBookingDTOs>.Fail("You are not authorized to view this booking.", HttpStatusCode.Forbidden);

            var dto = mapper.Map<GetBookingDTOs>(booking);
            return Response<GetBookingDTOs>.Success(dto, "Booking retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting booking with id: {Id}", id);
            return Response<GetBookingDTOs>.Fail("Failed to retrieve booking.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetBookingDTOs>> GetMyBookingsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetBookingDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new BookingFilter
            {
                UserId = userId,
                PageNumber = page.PageNumber,
                PageSize = page.PageSize
            }, "Your bookings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting user bookings");
            return PagedResponse<GetBookingDTOs>.Fail("Failed to retrieve bookings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetBookingDTOs>> GetBookingsByStadiumIdAsync(Guid stadiumId, ValidFilter page) =>
        await GetStadiumBookingsAsync(stadiumId, new BookingFilter { PageNumber = page.PageNumber, PageSize = page.PageSize });

    public async Task<PagedResponse<GetBookingDTOs>> GetStadiumBookingsAsync(Guid stadiumId, BookingFilter filter)
    {
        try
        {
            var stadium = await stadiumRepository.GetByIdAsync(stadiumId);
            if (stadium == null)
                return PagedResponse<GetBookingDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (stadium.OwnerId != GetCurrentUserId() && !IsAdmin())
                return PagedResponse<GetBookingDTOs>.Fail("You are not authorized to view bookings of this stadium.", HttpStatusCode.Forbidden);

            filter.StadiumId = stadiumId;
            if (filter.From != null) filter.From = ScheduleHelper.ToUtc(filter.From.Value);
            if (filter.To != null) filter.To = ScheduleHelper.ToUtc(filter.To.Value);

            var result = await bookingRepository.GetAllAsync(filter);
            var dto = mapper.Map<List<GetBookingDTOs>>(result.Data ?? []);

            return PagedResponse<GetBookingDTOs>.Success(dto, result.TotalRecords, result.PageNumber, result.PageSize,
                "Stadium bookings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting calendar bookings for stadium: {StadiumId}", stadiumId);
            return PagedResponse<GetBookingDTOs>.Fail("Failed to retrieve bookings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetBookingDTOs>> GetBookingsByStatusAsync(string status, ValidFilter page)
    {
        try
        {
            return await PageAsync(new BookingFilter { Status = status, PageNumber = page.PageNumber, PageSize = page.PageSize },
                $"Bookings with status '{status}' retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting bookings by status: {Status}", status);
            return PagedResponse<GetBookingDTOs>.Fail("Failed to retrieve bookings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetBookingDTOs>> GetUpcomingBookingsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetBookingDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new BookingFilter
            {
                UserId = userId,
                From = DateTime.UtcNow,
                SortAscending = true, // ближайшие первыми
                PageNumber = page.PageNumber,
                PageSize = page.PageSize
            }, "Upcoming bookings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting upcoming bookings");
            return PagedResponse<GetBookingDTOs>.Fail("Failed to retrieve bookings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<PagedResponse<GetBookingDTOs>> GetPastBookingsAsync(ValidFilter page)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return PagedResponse<GetBookingDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            return await PageAsync(new BookingFilter
            {
                UserId = userId,
                To = DateTime.UtcNow,
                PageNumber = page.PageNumber,
                PageSize = page.PageSize
            }, "Past bookings retrieved successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while getting past bookings");
            return PagedResponse<GetBookingDTOs>.Fail("Failed to retrieve bookings.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetBookingDTOs>> CreateBookingAsync(CreateBookingDTOs dto)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetBookingDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            // Проверяем что стадион существует
            var stadium = await stadiumRepository.GetByIdAsync(dto.StadiumId);
            if (stadium == null)
                return Response<GetBookingDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

            if (!stadium.IsActive || !stadium.IsApproved)
                return Response<GetBookingDTOs>.Fail("Stadium is not available for booking.", HttpStatusCode.BadRequest);

            var startTime = ScheduleHelper.ToUtc(dto.StartTime);
            var endTime = ScheduleHelper.ToUtc(dto.EndTime);

            // Для обычного стадиона всегда бронируется весь объект
            var bookingType = stadium.VenueType == "computer_club" ? dto.BookingType : "full_venue";

            List<PCWorkstation> workstations = [];
            if (bookingType == "specific_pcs")
            {
                var workstationIds = dto.WorkstationIds.Distinct().ToList();
                if (workstationIds.Count == 0)
                    return Response<GetBookingDTOs>.Fail("Select at least one workstation.", HttpStatusCode.BadRequest);

                workstations = await workstationRepository.GetByIdsAsync(stadium.Id, workstationIds);
                if (workstations.Count != workstationIds.Count)
                    return Response<GetBookingDTOs>.Fail("One or more workstations were not found in this club.", HttpStatusCode.BadRequest);

                var unavailable = workstations.Where(w => !w.IsAvailable).Select(w => w.WorkstationNumber).ToList();
                if (unavailable.Count > 0)
                    return Response<GetBookingDTOs>.Fail($"Workstations not available: {string.Join(", ", unavailable)}.", HttpStatusCode.BadRequest);
            }

            var amenityIds = dto.AmenityIds.Distinct().ToList();
            var amenities = await amenityRepository.GetByIdsAsync(stadium.Id, amenityIds);
            if (amenities.Count != amenityIds.Count)
                return Response<GetBookingDTOs>.Fail("One or more amenities were not found for this stadium.", HttpStatusCode.BadRequest);

            // Проверка свободного времени и вставка — под блокировкой объекта, иначе параллельные запросы
            // на один слот оба проходят проверку (двойная бронь). Без Commit блокировка снимается откатом.
            await using var venueLockHandle = await venueLock.AcquireAsync(stadium.Id);

            var (error, status, basePrice) = await ValidateAndCalculateAsync(
                stadium, startTime, endTime, bookingType, workstations, null);
            if (error != null)
                return Response<GetBookingDTOs>.Fail(error, status);

            var amenitiesPrice = amenities.Sum(a => a.AdditionalPrice);
            var totalPrice = basePrice + amenitiesPrice;

            if (dto.PrepaymentAmount > totalPrice)
                return Response<GetBookingDTOs>.Fail("Prepayment amount cannot exceed the total price.", HttpStatusCode.BadRequest);

            var booking = mapper.Map<Booking>(dto);
            booking.Id = Guid.NewGuid();
            booking.UserId = userId;
            booking.StartTime = startTime;
            booking.EndTime = endTime;
            booking.BookingType = bookingType;
            booking.Status = "pending";
            booking.CreatedAt = DateTime.UtcNow;
            booking.AmenitiesPrice = amenitiesPrice;
            booking.TotalPrice = totalPrice;

            booking.BookingPCs = workstations.Select(w => new BookingPC
            {
                Id = Guid.NewGuid(),
                BookingId = booking.Id,
                WorkstationId = w.Id,
                PricePerHour = w.PricePerHour,
                CreatedAt = DateTime.UtcNow
            }).ToList();

            booking.BookingAmenities = amenities.Select(a => new BookingAmenity
            {
                Id = Guid.NewGuid(),
                BookingId = booking.Id,
                AmenityId = a.Id,
                Price = a.AdditionalPrice
            }).ToList();

            await bookingRepository.CreateAsync(booking);
            await venueLockHandle.CommitAsync();

            var result = await bookingRepository.GetByIdAsync(booking.Id);
            var resultDto = mapper.MapOrDefault<GetBookingDTOs>(result);

            await notificationService.NotifyAsync(userId, "booking_confirmed", "Booking created",
                $"Your booking at '{stadium.Name}' on {startTime:dd MMM yyyy, HH:mm} - {endTime:HH:mm} UTC has been created. " +
                $"Total price: {totalPrice:F2}. Please complete the payment to confirm it.");

            await notificationService.NotifyAsync(stadium.OwnerId, "booking_confirmed", "New booking",
                $"A new booking was made at '{stadium.Name}' on {startTime:dd MMM yyyy, HH:mm} - {endTime:HH:mm} UTC.");

            return Response<GetBookingDTOs>.Success(resultDto, "Booking created successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while creating booking");
            return Response<GetBookingDTOs>.Fail("Failed to create booking.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<GetBookingDTOs>> UpdateBookingAsync(Guid id, UpdateBookingDTOs dto)
    {
        IVenueLockHandle? venueLockHandle = null; // берётся только при переносе времени
        try
        {
            var booking = await bookingRepository.GetByIdAsync(id);
            if (booking == null)
                return Response<GetBookingDTOs>.Fail("Booking not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<GetBookingDTOs>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var isAdmin = IsAdmin();
            if (booking.UserId != userId && !isAdmin)
                return Response<GetBookingDTOs>.Fail("You are not authorized to update this booking.", HttpStatusCode.Forbidden);

            // Статус меняется только через оплату/отмену/подтверждение владельцем
            if (dto.Status != null && !isAdmin)
                return Response<GetBookingDTOs>.Fail("Booking status cannot be changed directly. Use payment or cancel endpoints.", HttpStatusCode.BadRequest);

            if (dto.StartTime != null || dto.EndTime != null)
            {
                if (booking.Status != "pending")
                    return Response<GetBookingDTOs>.Fail("Only unpaid (pending) bookings can be rescheduled.", HttpStatusCode.BadRequest);

                var startTime = ScheduleHelper.ToUtc(dto.StartTime ?? booking.StartTime);
                var endTime = ScheduleHelper.ToUtc(dto.EndTime ?? booking.EndTime);

                var stadium = await stadiumRepository.GetByIdAsync(booking.StadiumId);
                if (stadium == null)
                    return Response<GetBookingDTOs>.Fail("Stadium not found.", HttpStatusCode.NotFound);

                var workstations = booking.BookingPCs.Select(bp => bp.Workstation).ToList();
                venueLockHandle = await venueLock.AcquireAsync(booking.StadiumId);
                var (error, status, basePrice) = await ValidateAndCalculateAsync(
                    stadium, startTime, endTime, booking.BookingType, workstations, booking.Id);
                if (error != null)
                    return Response<GetBookingDTOs>.Fail(error, status);

                booking.StartTime = startTime;
                booking.EndTime = endTime;
                booking.TotalPrice = basePrice + booking.AmenitiesPrice;
                dto.StartTime = null;
                dto.EndTime = null;
            }

            if (dto.PrepaymentAmount != null && (dto.PrepaymentAmount < 0 || dto.PrepaymentAmount > booking.TotalPrice))
                return Response<GetBookingDTOs>.Fail("Prepayment amount must be between 0 and the total price.", HttpStatusCode.BadRequest);

            mapper.Map(dto, booking);
            await bookingRepository.UpdateAsync(booking);
            if (venueLockHandle != null)
                await venueLockHandle.CommitAsync();

            var result = await bookingRepository.GetByIdAsync(id);
            var resultDto = mapper.MapOrDefault<GetBookingDTOs>(result);

            return Response<GetBookingDTOs>.Success(resultDto, "Booking updated successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while updating booking with id: {Id}", id);
            return Response<GetBookingDTOs>.Fail("Failed to update booking.", HttpStatusCode.InternalServerError);
        }
        finally
        {
            if (venueLockHandle != null)
                await venueLockHandle.DisposeAsync();
        }
    }

    public async Task<Response<bool>> CancelBookingAsync(Guid id, string? reason)
    {
        try
        {
            var booking = await bookingRepository.GetByIdAsync(id);
            if (booking == null)
                return Response<bool>.Fail("Booking not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (string.IsNullOrEmpty(userId))
                return Response<bool>.Fail("User not found in claims.", HttpStatusCode.Unauthorized);

            var isOwner = booking.Stadium.OwnerId == userId;
            var isAdmin = IsAdmin();
            if (booking.UserId != userId && !isOwner && !isAdmin)
                return Response<bool>.Fail("You are not authorized to cancel this booking.", HttpStatusCode.Forbidden);

            if (booking.Status is "cancelled" or "completed")
                return Response<bool>.Fail($"Booking is already {booking.Status}.", HttpStatusCode.BadRequest);

            // Возврат средств по правилам владельца:
            // отмена владельцем/админом — 100%, пользователем заранее — RefundPercentage, поздно — 0%
            decimal refundAmount = 0;
            if (booking.Payment is { Status: "completed" })
            {
                var hoursBeforeStart = (booking.StartTime - DateTime.UtcNow).TotalHours;
                var refundPercentage = isOwner || isAdmin
                    ? 100
                    : hoursBeforeStart >= booking.Stadium.FreeCancellationHours
                        ? booking.Stadium.RefundPercentage
                        : 0;

                refundAmount = Math.Round(booking.Payment.Amount * refundPercentage / 100m, 2);
                if (refundAmount > 0)
                {
                    // Сначала деньги возвращает шлюз, и только потом отменяем бронь:
                    // если возврат не прошёл, бронь остаётся как была и отмену можно повторить
                    string refundId;
                    try
                    {
                        refundId = await paymentGateway.RefundAsync(booking.Payment.TransactionId!, refundAmount);
                    }
                    catch (Exception ex)
                    {
                        logger.LogError(ex, "Refund failed for booking {BookingId}", booking.Id);
                        return Response<bool>.Fail("Refund could not be processed by the payment provider. The booking was not cancelled, please try again later.",
                            HttpStatusCode.BadGateway);
                    }

                    booking.Payment.Status = "refunded";
                    booking.Payment.RefundedAmount = refundAmount;
                    booking.Payment.RefundTransactionId = refundId;
                    booking.Payment.RefundedAt = DateTime.UtcNow;
                }
            }

            booking.Status = "cancelled";
            booking.CancelledAt = DateTime.UtcNow;
            booking.CancellationReason = reason;
            booking.RefundAmount = refundAmount;
            await bookingRepository.UpdateAsync(booking);

            var message = $"Booking at '{booking.Stadium.Name}' on {booking.StartTime:dd MMM yyyy, HH:mm} UTC has been cancelled." +
                          (refundAmount > 0 ? $" Refund amount: {refundAmount:F2}." : string.Empty) +
                          (string.IsNullOrEmpty(reason) ? string.Empty : $" Reason: {reason}");

            if (booking.UserId != userId)
                await notificationService.NotifyAsync(booking.UserId, "booking_cancelled", "Booking cancelled", message);

            if (!isOwner)
                await notificationService.NotifyAsync(booking.Stadium.OwnerId, "booking_cancelled", "Booking cancelled", message);

            return Response<bool>.Success(true, refundAmount > 0
                ? $"Booking cancelled successfully. Refund amount: {refundAmount:F2}."
                : "Booking cancelled successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while cancelling booking with id: {Id}", id);
            return Response<bool>.Fail("Failed to cancel booking.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> ConfirmBookingAsync(Guid id)
    {
        try
        {
            var booking = await bookingRepository.GetByIdAsync(id);
            if (booking == null)
                return Response<bool>.Fail("Booking not found.", HttpStatusCode.NotFound);

            var userId = GetCurrentUserId();
            if (booking.Stadium.OwnerId != userId && !IsAdmin())
                return Response<bool>.Fail("Only the stadium owner can confirm this booking.", HttpStatusCode.Forbidden);

            if (booking.Status != "pending")
                return Response<bool>.Fail($"Only pending bookings can be confirmed. Current status: {booking.Status}.", HttpStatusCode.BadRequest);

            booking.Status = "confirmed";
            await bookingRepository.UpdateAsync(booking);

            await notificationService.NotifyAsync(booking.UserId, "booking_confirmed", "Booking confirmed",
                $"Your booking at '{booking.Stadium.Name}' on {booking.StartTime:dd MMM yyyy, HH:mm} UTC has been confirmed by the owner.");

            return Response<bool>.Success(true, "Booking confirmed successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while confirming booking with id: {Id}", id);
            return Response<bool>.Fail("Failed to confirm booking.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> DeleteBookingAsync(Guid id)
    {
        try
        {
            var booking = await bookingRepository.GetByIdAsync(id);
            if (booking == null)
                return Response<bool>.Fail("Booking not found.", HttpStatusCode.NotFound);

            await bookingRepository.DeleteAsync(booking);

            return Response<bool>.Success(true, "Booking deleted successfully.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while deleting booking with id: {Id}", id);
            return Response<bool>.Fail("Failed to delete booking.", HttpStatusCode.InternalServerError);
        }
    }

    public async Task<Response<bool>> CheckAvailabilityAsync(Guid stadiumId, DateTime startTime, DateTime endTime)
    {
        try
        {
            startTime = ScheduleHelper.ToUtc(startTime);
            endTime = ScheduleHelper.ToUtc(endTime);

            var isAvailable = await bookingRepository.IsStadiumAvailableAsync(stadiumId, startTime, endTime) &&
                              (await blockedTimeRepository.GetOverlappingAsync(stadiumId, startTime, endTime, null)).Count == 0;

            return Response<bool>.Success(isAvailable,
                isAvailable ? "Stadium is available." : "Stadium is not available.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while checking availability for stadium: {StadiumId}", stadiumId);
            return Response<bool>.Fail("Failed to check availability.", HttpStatusCode.InternalServerError);
        }
    }

    // Проверка времени (расписание, блокировки, пересечения) и расчёт стоимости аренды без доп. услуг
    private async Task<(string? Error, HttpStatusCode Status, decimal Price)> ValidateAndCalculateAsync(
        Stadium stadium, DateTime startTime, DateTime endTime, string bookingType,
        List<PCWorkstation> workstations, Guid? excludeBookingId)
    {
        if (startTime >= endTime)
            return ("End time must be after start time.", HttpStatusCode.BadRequest, 0);

        if (startTime < DateTime.UtcNow)
            return ("Cannot book in the past.", HttpStatusCode.BadRequest, 0);

        if ((endTime - startTime).TotalMinutes < 30)
            return ("Minimum booking duration is 30 minutes.", HttpStatusCode.BadRequest, 0);

        var schedules = await scheduleRepository.GetByStadiumIdAsync(stadium.Id);
        if (!ScheduleHelper.IsWithinSchedule(schedules, startTime, endTime))
            return ("Selected time is outside of the stadium working hours.", HttpStatusCode.BadRequest, 0);

        var workstationIds = workstations.Select(w => w.Id).ToList();
        var blocked = await blockedTimeRepository.GetOverlappingAsync(
            stadium.Id, startTime, endTime, bookingType == "specific_pcs" ? workstationIds : null);
        if (blocked.Count > 0)
            return ("Selected time is blocked by the owner (maintenance or private use).", HttpStatusCode.Conflict, 0);

        if (bookingType == "specific_pcs")
        {
            var overlapping = (await bookingRepository.GetActiveByStadiumAndRangeAsync(stadium.Id, startTime, endTime))
                .Where(b => b.Id != excludeBookingId)
                .ToList();

            if (overlapping.Any(b => b.BookingType == "full_venue"))
                return ("The whole club is booked for the selected time.", HttpStatusCode.Conflict, 0);

            var busy = overlapping
                .SelectMany(b => b.BookingPCs)
                .Where(bp => workstationIds.Contains(bp.WorkstationId))
                .Select(bp => workstations.First(w => w.Id == bp.WorkstationId).WorkstationNumber)
                .Distinct()
                .ToList();

            if (busy.Count > 0)
                return ($"Workstations already booked for the selected time: {string.Join(", ", busy)}.", HttpStatusCode.Conflict, 0);
        }
        else
        {
            var isAvailable = await bookingRepository.IsStadiumAvailableAsync(stadium.Id, startTime, endTime, excludeBookingId);
            if (!isAvailable)
                return ("Stadium is not available for the selected time.", HttpStatusCode.Conflict, 0);
        }

        // Расчёт стоимости: часы × цена за час (по ПК / полный зал / стадион) с учётом скидки
        var hours = (decimal)(endTime - startTime).TotalHours;
        var pricePerHour = bookingType == "specific_pcs"
            ? workstations.Sum(w => w.PricePerHour)
            : stadium.VenueType == "computer_club"
                ? stadium.FullVenuePricePerHour ?? stadium.PricePerHour
                : stadium.PricePerHour;

        var price = ScheduleHelper.ApplyDiscount(Math.Round(hours * pricePerHour, 2), stadium.DiscountPercentage);
        return (null, HttpStatusCode.OK, price);
    }
}
