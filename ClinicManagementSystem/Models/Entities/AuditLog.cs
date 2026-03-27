using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class AuditLog
{
    public int Id { get; set; }

    [Display(Name = "Кто"), StringLength(256)]
    public string? ActorUserId { get; set; }

    [Required, Display(Name = "Действие"), StringLength(50)]
    public string Action { get; set; } = string.Empty; // Create/Update/Delete/Login...

    [Required, Display(Name = "Сущность"), StringLength(100)]
    public string EntityName { get; set; } = string.Empty;

    [Display(Name = "EntityId"), StringLength(100)]
    public string? EntityId { get; set; }

    [Display(Name = "Когда")]
    public DateTime AtUtc { get; set; } = DateTime.UtcNow;

    [Display(Name = "Детали"), StringLength(4000)]
    public string? Details { get; set; }
}

