using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class TreatmentEntry
{
    public int Id { get; set; }

    [Required]
    public int PatientId { get; set; }

    [Required]
    public int DoctorId { get; set; }

    [Required]
    public DateTime Date { get; set; } = DateTime.UtcNow;

    [Required, Display(Name = "Назначения / заметки"), StringLength(2000)]
    public string Notes { get; set; } = string.Empty;
}
