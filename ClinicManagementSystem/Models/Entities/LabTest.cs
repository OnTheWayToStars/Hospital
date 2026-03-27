using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class LabTest
{
    public int Id { get; set; }

    [Required]
    public int PatientId { get; set; }

    [Required]
    public int TestTypeId { get; set; }

    [Display(Name = "Дата")]
    public DateTime TestedAt { get; set; } = DateTime.UtcNow;

    [Display(Name = "Результат"), StringLength(2000)]
    public string? Result { get; set; }
}

