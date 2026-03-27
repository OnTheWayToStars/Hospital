namespace ClinicManagementSystem.Services;

public interface IClinicDbRoutinesService
{
    Task AssignDoctorToPatientAsync(int patientId, int doctorId, CancellationToken ct = default);
    Task DischargePatientAsync(int patientId, DateTime? dischargeDateUtc = null, CancellationToken ct = default);
    Task<int> GetDoctorActivePatientsCountAsync(int doctorId, CancellationToken ct = default);
    Task<int> GetPatientTreatmentEntriesCountAsync(int patientId, CancellationToken ct = default);
}
