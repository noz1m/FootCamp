namespace Domain.Entities;

public class Match
{
     public Guid Id { get; set; }
    public Guid StadiumId { get; set; }
    public Stadium Stadium { get; set; } = null!;
    public string CreatorId { get; set; } = null!;
    public ApplicationUser Creator { get; set; } = null!;
    public Guid? BookingId { get; set; } // ADD: Встреча на основе бронирования
    public Booking? Booking { get; set; } // ADD
    public string? Title { get; set; } // ADD: Название встречи
    public bool IsPublic { get; set; } = true; // ADD: Публичная/приватная
    public Guid? SportTypeId { get; set; } // ADD: Вид спорта
    public SportType? SportType { get; set; } // ADD
    public Guid? GameId { get; set; } // ADD: Игра (для киберспорта)
    public SupportedGame? Game { get; set; } // ADD
    public string? TournamentFormat { get; set; } // ADD: casual, 1v1, 2v2, 5v5, tournament
    public string? SkillLevel { get; set; } // ADD: beginner, intermediate, pro
    public DateTime MatchTime { get; set; }
    public int MaxPlayers { get; set; }
    public int CurrentPlayers { get; set; } = 0; // ADD: Текущее количество игроков
    public decimal PricePerPlayer { get; set; } // ADD: Цена за игрока
    public string Status { get; set; } = null!; // open, full, in_progress, completed, cancelled
    public string? Description { get; set; } // ADD: Описание матча
    public string? StreamUrl { get; set; } // Трансляция на Twitch/YouTube
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow; // ADD

    // navigation properties
    public List<MatchRequest> Requests { get; set; } = [];
    public List<MeetingMessage> Messages { get; set; } = [];
}
