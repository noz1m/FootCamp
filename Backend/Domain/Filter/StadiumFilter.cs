using Domain.Pagination;

namespace Domain.Filter;

public class StadiumFilter : ValidFilter
{
    public string? Name { get; set; }
    public string? Location { get; set; }
    public int? MinCapacity { get; set; }
    public int? MaxCapacity { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public double? RadiusKm { get; set; }
    public double? MinRating { get; set; }
    public string? OwnerEmail { get; set; }
    public DateTime? CreatedFrom { get; set; }
    public DateTime? CreatedTo { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsApproved { get; set; }
    public string? Search { get; set; }              // поиск по названию/адресу
    public Guid? SportTypeId { get; set; }
    public string? VenueType { get; set; }           // stadium, computer_club
    public List<string> Amenities { get; set; } = []; // parking, shower ...
    public DateTime? AvailableFrom { get; set; }     // доступность по дате/времени
    public DateTime? AvailableTo { get; set; }
    public string? OwnerId { get; set; }

    // Фильтры для компьютерных клубов
    public string? Game { get; set; }                // наличие конкретной игры
    public string? WorkstationType { get; set; }     // standard, vip, console
    public int? MinRamGb { get; set; }
    public string? Gpu { get; set; }

    public string? SortBy { get; set; }              // price, rating, distance, created
    public bool SortDescending { get; set; } = false;
}