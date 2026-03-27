using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Supplier
{
    public int Id { get; set; }

    [Required, Display(Name = "Поставщик"), StringLength(200)]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Телефон"), StringLength(30)]
    public string? Phone { get; set; }
}

