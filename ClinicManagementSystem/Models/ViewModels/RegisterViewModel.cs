using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels;

public class RegisterViewModel
{
    [Required, EmailAddress, Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Пароль")]
    public string Password { get; set; } = string.Empty;

    [Required, DataType(DataType.Password), Display(Name = "Подтверждение пароля")]
    [Compare(nameof(Password))]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required, Display(Name = "Имя"), StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, Display(Name = "Фамилия"), StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Специализация"), StringLength(100)]
    public string? Specialty { get; set; }
}
