using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Patient
{
    public int Id { get; set; }

    [Required, Display(Name = "Имя"), StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, Display(Name = "Фамилия"), StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required, Display(Name = "Дата рождения")]
    public DateOnly DateOfBirth { get; set; }

    [Display(Name = "Телефон"), StringLength(30)]
    public string? Phone { get; set; }

    [Display(Name = "Страховка"), StringLength(100)]
    public string? Insurance { get; set; }

    [Display(Name = "Диагноз / болезнь"), StringLength(300)]
    public string? Disease { get; set; }

    [Display(Name = "Лечащий врач")]
    public int? DoctorId { get; set; }

    [Display(Name = "Дата поступления")]
    public DateTime AdmissionDate { get; set; } = DateTime.UtcNow;

    [Display(Name = "Дата выписки")]
    public DateTime? DischargeDate { get; set; }
}

