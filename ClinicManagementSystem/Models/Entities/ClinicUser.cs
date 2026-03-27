using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

// Represents existing Users table in Clinic DB (NOT ASP.NET Identity AspNetUsers).
public class ClinicUser
{
    public int Id { get; set; }

    [Required, Display(Name = "Логин"), StringLength(100)]
    public string Username { get; set; } = string.Empty;

    [Display(Name = "Роль"), StringLength(50)]
    public string? Role { get; set; }
}

