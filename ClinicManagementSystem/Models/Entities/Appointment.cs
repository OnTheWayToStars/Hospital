using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Appointment
{
    public int Id { get; set; }

    [Required]
    public int PatientId { get; set; }

    [Required]
    public int DoctorId { get; set; }

    [Required, Display(Name = "Дата и время")]
    public DateTime ScheduledAt { get; set; }

    [Required, Display(Name = "Статус"), StringLength(20)]
    public string Status { get; set; } = "scheduled"; // scheduled/confirmed/completed/cancelled
}

