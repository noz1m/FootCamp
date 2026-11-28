namespace Domain.DTOs.StadiumScheduleDTOs;

public class GetStadiumScheduleDTOs
{
    public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public int DayOfWeek { get; set; }
    public TimeOnly OpenTime { get; set; }
    public TimeOnly CloseTime { get; set; }
}
