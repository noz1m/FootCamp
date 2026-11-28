namespace Domain.Entities;

public class SportType
{
    public Guid Id { get; set; }
    public string Name { get; set; } = null!; // football, volleyball, basketball, tennis, cybersport
    public string? Icon { get; set; } // URL иконки
    public bool IsPhysical { get; set; } = true; // true для спорта, false для киберспорта
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // navigation properties
    public List<Stadium> Stadiums { get; set; } = [];
}
