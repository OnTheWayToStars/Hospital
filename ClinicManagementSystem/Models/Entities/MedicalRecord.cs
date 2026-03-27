using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class MedicalRecord
{
    public int Id { get; set; }

    [Required]
    public int AppointmentId { get; set; }

    [Display(Name = "Жалобы/Описание"), StringLength(2000)]
    public string? Notes { get; set; }

    [Display(Name = "Создано")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

