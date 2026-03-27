using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Medication
{
    public int Id { get; set; }

    [Required, Display(Name = "Название"), StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Описание"), StringLength(1000)]
    public string? Description { get; set; }
}

