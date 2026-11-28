namespace Domain.Entities;

public class Stadium
{
    public Guid Id { get; set; }
    public string OwnerId { get; set; } = null!;
    public ApplicationUser Owner { get; set; } = null!; // ADD: Navigation property
    public Guid? SportTypeId { get; set; } // ADD: Вид спорта
    public SportType? SportType { get; set; } // ADD
    public string VenueType { get; set; } = "stadium"; // ADD: stadium, computer_club
    public string Name { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Address { get; set; } = null!; // ADD: Полный адрес
    public string City { get; set; } = null!; // ADD: Город
    public decimal PricePerHour { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public bool IsActive { get; set; } = true; // ADD: Активен ли стадион
    public bool IsApproved { get; set; } = false; // ADD: Одобрен ли админом (модерация)
    public string? ModerationComment { get; set; } // ADD: Причина отклонения
    public decimal? FullVenuePricePerHour { get; set; } // ADD: Цена полного бронирования (для компьютерных клубов)
    public int DiscountPercentage { get; set; } = 0; // ADD: Скидка / спецпредложение (0-100)
    public int FreeCancellationHours { get; set; } = 24; // ADD: За сколько часов до начала можно отменить с возвратом
    public int RefundPercentage { get; set; } = 100; // ADD: Процент возврата при своевременной отмене
    public int Capacity { get; set; } // ADD: Вместимость
    public string? Facilities { get; set; } // ADD: Удобства (раздевалка, душ и т.д.)
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; } // ADD

    // navigation properties
    public List<StadiumPhoto> Photos { get; set; } = [];
    public List<Booking> Bookings { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];
    public List<Match> Matches { get; set; } = []; // ADD: Матчи на стадионе
    public List<StadiumSchedule> Schedules { get; set; } = [];
    public List<StadiumAmenity> Amenities { get; set; } = [];
    public List<BlockedTime> BlockedTimes { get; set; } = [];
    public List<Favorite> Favorites { get; set; } = [];
    public ComputerClubSpec? ComputerClubSpec { get; set; }
    public List<PCWorkstation> Workstations { get; set; } = [];
    public List<SupportedGame> SupportedGames { get; set; } = [];
}