namespace Domain.DTOs.PlayerDTOs;

// Достижение (бейдж). Возвращаются все достижения: полученные и с прогрессом до получения
public class AchievementDTOs
{
    public string Code { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public bool IsEarned { get; set; }
    public int Progress { get; set; } // текущее значение
    public int Target { get; set; }   // сколько нужно для получения
}
