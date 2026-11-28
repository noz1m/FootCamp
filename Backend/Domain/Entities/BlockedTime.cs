namespace Domain.Entities;

public class BlockedTime
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public Stadium Stadium { get; set; } = null!;
    public Guid? WorkstationId { get; set; } // null — блокируется весь объект, иначе конкретный ПК
    public PCWorkstation? Workstation { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public string? Reason { get; set; } // техобслуживание, ремонт, личные нужды
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
