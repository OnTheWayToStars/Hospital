using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class PatientDiagnosis
{
    public int Id { get; set; }

    [Required]
    public int PatientId { get; set; }

    [Required, Display(Name = "Диагноз"), StringLength(250)]
    public string DiagnosisName { get; set; } = string.Empty;

    [Display(Name = "Дата")]
    public DateTime DiagnosedAt { get; set; } = DateTime.UtcNow;
}

