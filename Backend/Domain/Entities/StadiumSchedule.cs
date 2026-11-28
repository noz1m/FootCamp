namespace Domain.Entities;

public class StadiumSchedule
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public Stadium Stadium { get; set; } = null!;
    public int DayOfWeek { get; set; } // 0-6 (0 = Sunday)
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
}
