using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.StadiumScheduleDTOs;

public class CreateStadiumScheduleDTOs
{
    [Range(0, 6, ErrorMessage = "Day of week must be between 0 (Sunday) and 6 (Saturday).")]
    public int DayOfWeek { get; set; }

    [Required(ErrorMessage = "Open time is required.")]
    public TimeOnly OpenTime { get; set; }

    [Required(ErrorMessage = "Close time is required.")]
    public TimeOnly CloseTime { get; set; }
}
