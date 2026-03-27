using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Billing
{
    public int Id { get; set; }

    [Required]
    public int PatientId { get; set; }

    [Required, Display(Name = "Сумма")]
    public decimal Amount { get; set; }

    [Required, Display(Name = "Оплачен")]
    public bool IsPaid { get; set; }

    [Display(Name = "Создано")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

