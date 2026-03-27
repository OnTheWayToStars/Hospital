using ClinicManagementSystem.Models.Entities;

namespace ClinicManagementSystem.Models.ViewModels;

public class DashboardViewModel
{
    public int DoctorsTotal { get; set; }
    public int ActivePatientsTotal { get; set; }

    public List<Doctor> Doctors { get; set; } = [];
    public PatientAdmitViewModel AdmitForm { get; set; } = new();
}

public class PatientAdmitViewModel
{
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public DateOnly DateOfBirth { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddYears(-30));
    public string? Phone { get; set; }
    public string? Disease { get; set; }
    public int? DoctorId { get; set; }
    public DateTime AdmissionDate { get; set; } = DateTime.UtcNow;
}
