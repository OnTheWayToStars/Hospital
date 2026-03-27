using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.Entities;

public class TestType
{
    public int Id { get; set; }

    [Required, Display(Name = "Тип анализа"), StringLength(200)]
    public string Name { get; set; } = string.Empty;
}

