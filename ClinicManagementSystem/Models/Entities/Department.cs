using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class Department
{
    public int Id { get; set; }

    [Required, Display(Name = "Название"), StringLength(150)]
    public string Name { get; set; } = string.Empty;
}

