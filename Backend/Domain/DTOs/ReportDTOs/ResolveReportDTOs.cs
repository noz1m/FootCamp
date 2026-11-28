using System.ComponentModel.DataAnnotations;

namespace Domain.DTOs.ReportDTOs;

public class ResolveReportDTOs
{
    // delete_content — удалить контент, block_user — заблокировать пользователя, reject — отклонить жалобу
    [Required(ErrorMessage = "Action is required.")]
    [RegularExpression("^(delete_content|block_user|reject)$", ErrorMessage = "Action must be: delete_content, block_user or reject.")]
    public string Action { get; set; } = null!;

    [StringLength(1000, ErrorMessage = "Admin response cannot exceed 1000 characters.")]
    public string? AdminResponse { get; set; }
}
