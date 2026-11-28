using Domain.DTOs.BlockedTimeDTOs;
using Domain.DTOs.BookingDTOs;
using Domain.DTOs.ComputerClubDTOs;
using Domain.DTOs.FavoriteDTOs;
using Domain.DTOs.MatchDTOs;
using Domain.DTOs.MatchRequestDTOs;
using Domain.DTOs.NotificationDTOs;
using Domain.DTOs.PaymentDTOs;
using Domain.DTOs.ReportDTOs;
using Domain.DTOs.ReviewDTOs;
using Domain.DTOs.SportTypeDTOs;
using Domain.DTOs.StadiumAmenityDTOs;
using Domain.DTOs.StadiumDTOs;
using Domain.DTOs.StadiumPhotoDTOs;
using Domain.DTOs.StadiumScheduleDTOs;
using Domain.DTOs.SupportedGameDTOs;
using Domain.DTOs.SystemLogDTOs;
using Domain.DTOs.TournamentDTOs;
using Domain.DTOs.UserDTOs;
using Domain.DTOs.WorkstationDTOs;
using Domain.Entities;
using Mapster;

namespace Infrastructure.Mapping;

// Правила маппинга (Mapster). Свойства с одинаковыми именами маппятся автоматически,
// здесь описаны только вычисляемые поля и частичные обновления.
//
// Update*DTOs → сущность: IgnoreNullValues — поле, не переданное в запросе (null), не меняет сущность.
// (В AutoMapper условие srcMember != null не работало для int?/decimal?/bool?/DateTime? — значения обнулялись.)
public class MappingConfig : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        // ===== STADIUM =====
        config.NewConfig<UpdateStadiumDTOs, Stadium>().IgnoreNullValues(true);

        config.NewConfig<Stadium, GetStadiumDTOs>()
            .Map(d => d.OwnerFullName, s => s.Owner != null ? s.Owner.FullName : string.Empty)
            .Map(d => d.AverageRating, s => s.Reviews.Any() ? s.Reviews.Average(r => r.Rating) : 0.0)
            .Map(d => d.TotalReviews, s => s.Reviews.Count)
            .Map(d => d.PhotoUrls, s => s.Photos.Select(p => p.PhotoUrl).ToList())
            .Map(d => d.SportTypeName, s => s.SportType != null ? s.SportType.Name : null)
            .Ignore(d => d.DistanceKm);

        // ===== SPORT TYPE / AMENITY =====
        config.NewConfig<UpdateSportTypeDTOs, SportType>().IgnoreNullValues(true);
        config.NewConfig<UpdateStadiumAmenityDTOs, StadiumAmenity>().IgnoreNullValues(true);

        // ===== FAVORITE =====
        config.NewConfig<Favorite, GetFavoriteDTOs>()
            .Map(d => d.StadiumName, s => s.Stadium != null ? s.Stadium.Name : null)
            .Map(d => d.Address, s => s.Stadium != null ? s.Stadium.Address : null)
            .Map(d => d.VenueType, s => s.Stadium != null ? s.Stadium.VenueType : null)
            .Map(d => d.PricePerHour, s => s.Stadium != null ? s.Stadium.PricePerHour : 0)
            .Map(d => d.PhotoUrl, s => s.Stadium != null
                ? s.Stadium.Photos.OrderByDescending(p => p.IsPrimary).Select(p => p.PhotoUrl).FirstOrDefault()
                : null);

        // ===== REPORT =====
        config.NewConfig<Report, GetReportDTOs>()
            .Map(d => d.ReporterFullName, s => s.Reporter != null ? s.Reporter.FullName : string.Empty);

        // ===== COMPUTER CLUB =====
        config.NewConfig<UpdateComputerClubDTOs, Stadium>().IgnoreNullValues(true);

        config.NewConfig<Stadium, GetComputerClubDTOs>()
            .Map(d => d.OwnerFullName, s => s.Owner != null ? s.Owner.FullName : string.Empty)
            .Map(d => d.TotalPCs, s => s.ComputerClubSpec != null ? s.ComputerClubSpec.TotalPCs : s.Workstations.Count)
            .Map(d => d.AvailablePCs, s => s.Workstations.Count(w => w.IsAvailable))
            .Map(d => d.VIPZoneAvailable, s => s.ComputerClubSpec != null && s.ComputerClubSpec.VIPZoneAvailable)
            .Map(d => d.ConsoleZoneAvailable, s => s.ComputerClubSpec != null && s.ComputerClubSpec.ConsoleZoneAvailable)
            .Map(d => d.AverageRating, s => s.Reviews.Any() ? s.Reviews.Average(r => r.Rating) : 0.0)
            .Map(d => d.TotalReviews, s => s.Reviews.Count)
            .Map(d => d.PhotoUrls, s => s.Photos.Select(p => p.PhotoUrl).ToList())
            .Map(d => d.Games, s => s.SupportedGames);

        // ===== WORKSTATION =====
        config.NewConfig<UpdateWorkstationDTOs, PCWorkstation>().IgnoreNullValues(true);

        // ===== TOURNAMENT =====
        config.NewConfig<Tournament, GetTournamentDTOs>()
            .Map(d => d.WinnerFullName, s => s.Winner != null ? s.Winner.FullName : null)
            .Map(d => d.Matches, s => s.Matches
                .OrderBy(m => m.Bracket == "winners" ? 0 : m.Bracket == "losers" ? 1 : 2)
                .ThenBy(m => m.Round)
                .ThenBy(m => m.Position))
            .Ignore(d => d.Standings);

        config.NewConfig<TournamentMatch, GetTournamentMatchDTOs>()
            .Map(d => d.Player1FullName, s => s.Player1 != null ? s.Player1.FullName : null)
            .Map(d => d.Player2FullName, s => s.Player2 != null ? s.Player2.FullName : null);

        // ===== BOOKING =====
        config.NewConfig<UpdateBookingDTOs, Booking>().IgnoreNullValues(true);

        config.NewConfig<Booking, GetBookingDTOs>()
            .Map(d => d.StadiumName, s => s.Stadium != null ? s.Stadium.Name : string.Empty)
            .Map(d => d.UserFullName, s => s.User != null ? s.User.FullName : string.Empty)
            .Map(d => d.PaymentStatus, s => s.Payment != null ? s.Payment.Status : null)
            .Map(d => d.WorkstationNumbers, s => s.BookingPCs
                .Where(bp => bp.Workstation != null)
                .Select(bp => bp.Workstation.WorkstationNumber)
                .ToList())
            .Map(d => d.Amenities, s => s.BookingAmenities
                .Where(ba => ba.Amenity != null)
                .Select(ba => ba.Amenity.AmenityType)
                .ToList());

        // ===== REVIEW =====
        config.NewConfig<UpdateReviewDTOs, Review>().IgnoreNullValues(true);

        config.NewConfig<Review, GetReviewDTOs>()
            .Map(d => d.StadiumName, s => s.Stadium != null ? s.Stadium.Name : string.Empty)
            .Map(d => d.UserFullName, s => s.User != null ? s.User.FullName : string.Empty)
            .Map(d => d.PhotoUrls, s => s.Photos.Select(p => p.PhotoUrl).ToList());

        // ===== PAYMENT =====
        config.NewConfig<UpdatePaymentDTOs, Payment>().IgnoreNullValues(true);

        config.NewConfig<Payment, GetPaymentDTOs>()
            .Map(d => d.UserFullName, s => s.User != null ? s.User.FullName : string.Empty);

        // ===== MATCH =====
        config.NewConfig<UpdateMatchDTOs, Match>().IgnoreNullValues(true);

        config.NewConfig<Match, GetMatchDTOs>()
            .Map(d => d.StadiumName, s => s.Stadium != null ? s.Stadium.Name : string.Empty)
            .Map(d => d.CreatorFullName, s => s.Creator != null ? s.Creator.FullName : string.Empty)
            .Map(d => d.SportTypeName, s => s.SportType != null ? s.SportType.Name : null)
            .Map(d => d.GameName, s => s.Game != null ? s.Game.GameName : null)
            .Map(d => d.Participants, s => s.Requests);

        // ===== MATCH REQUEST =====
        config.NewConfig<UpdateMatchRequestDTOs, MatchRequest>().IgnoreNullValues(true);

        config.NewConfig<MatchRequest, GetMatchRequestDTOs>()
            .Map(d => d.MatchTime, s => s.Match != null ? s.Match.MatchTime : default)
            .Map(d => d.UserFullName, s => s.User != null ? s.User.FullName : string.Empty)
            .Map(d => d.MatchTitle, s => s.Match != null ? s.Match.Title : null)
            .Map(d => d.UserAvatarUrl, s => s.User != null ? s.User.AvatarUrl : null);

        // ===== USER =====
        config.NewConfig<UpdateUserDTO, ApplicationUser>().IgnoreNullValues(true);

        config.NewConfig<ApplicationUser, GetUserDTO>()
            .Ignore(d => d.Role) // роль грузится отдельно через UserManager
            .Map(d => d.IsBlocked, s => !s.IsActive);

        // Простые пары (Create*DTOs → сущность, сущность → Get*DTOs без вычисляемых полей)
        // маппятся по совпадающим именам без отдельной настройки.
    }

    // Единая конфигурация для приложения и тестов
    public static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        new MappingConfig().Register(config);
        return config;
    }
}
