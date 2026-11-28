using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.TournamentDTOs;

public class RecordScoreDTOs
{
    [Range(0, 1000, ErrorMessage = "Score must be between 0 and 1000.")]
    public int Score1 { get; set; }

    [Range(0, 1000, ErrorMessage = "Score must be between 0 and 1000.")]
    public int Score2 { get; set; }

    // Необязательная статистика для шутеров — из неё считается средний KDA игрока
    [Range(0, 1000)] public int? Player1Kills { get; set; }
    [Range(0, 1000)] public int? Player1Deaths { get; set; }
    [Range(0, 1000)] public int? Player1Assists { get; set; }
    [Range(0, 1000)] public int? Player2Kills { get; set; }
    [Range(0, 1000)] public int? Player2Deaths { get; set; }
    [Range(0, 1000)] public int? Player2Assists { get; set; }
}
