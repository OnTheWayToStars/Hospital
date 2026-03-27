using Microsoft.AspNetCore.Identity;

namespace ClinicManagementSystem.Models.Identity;

public class ApplicationUser : IdentityUser
{
    public int? DoctorId { get; set; }
}
