using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.AuthDTOs;

public class RefreshTokenDTOs
{
    // Мобильные клиенты передают токен в теле; веб-клиент — в httpOnly cookie (тогда поле пустое)
    public string? RefreshToken { get; set; }
}
