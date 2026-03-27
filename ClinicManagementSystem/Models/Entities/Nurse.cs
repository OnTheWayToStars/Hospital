using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Nurse
{
    public int Id { get; set; }

    [Required, Display(Name = "Имя"), StringLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required, Display(Name = "Фамилия"), StringLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Display(Name = "Отделение")]
    public int? DepartmentId { get; set; }
}

