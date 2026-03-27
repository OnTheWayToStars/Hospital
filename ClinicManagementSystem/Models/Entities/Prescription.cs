using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Prescription
{
    public int Id { get; set; }

    [Required]
    public int AppointmentId { get; set; }

    [Required]
    public int MedicationId { get; set; }

    [Display(Name = "Дозировка"), StringLength(100)]
    public string? Dosage { get; set; }

    [Display(Name = "Инструкции"), StringLength(1000)]
    public string? Instructions { get; set; }
}

