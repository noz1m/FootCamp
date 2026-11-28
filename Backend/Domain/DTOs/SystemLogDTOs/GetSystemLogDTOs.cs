namespace Domain.DTOs.SystemLogDTOs;

public class GetSystemLogDTOs
{
    public Guid Id { get; set; }
    public string? UserId { get; set; }
    public string Method { get; set; } = null!;
    public string Path { get; set; } = null!;
    public int StatusCode { get; set; }
    public long DurationMs { get; set; }
    public string? IpAddress { get; set; }
    public DateTime CreatedAt { get; set; }
}
