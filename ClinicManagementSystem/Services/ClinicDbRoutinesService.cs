using ClinicManagementSystem.Models.Data;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Services;

public class ClinicDbRoutinesService : IClinicDbRoutinesService
{
    private readonly ClinicContext _db;

    public ClinicDbRoutinesService(ClinicContext db)
    {
        _db = db;
    }

    public Task AssignDoctorToPatientAsync(int patientId, int doctorId, CancellationToken ct = default)
    {
        return _db.Database.ExecuteSqlInterpolatedAsync(
            $"CALL clinic_api.sp_assign_doctor_to_patient({patientId}, {doctorId})",
            ct);
    }

    public Task DischargePatientAsync(int patientId, DateTime? dischargeDateUtc = null, CancellationToken ct = default)
    {
        var effectiveDate = dischargeDateUtc ?? DateTime.UtcNow;
        return _db.Database.ExecuteSqlInterpolatedAsync(
            $"CALL clinic_api.sp_discharge_patient({patientId}, {effectiveDate})",
            ct);
    }

    public Task<int> GetDoctorActivePatientsCountAsync(int doctorId, CancellationToken ct = default)
    {
        return _db.Database
            .SqlQuery<int>($"SELECT clinic_api.fn_get_doctor_active_patients_count({doctorId})")
            .SingleAsync(ct);
    }

    public Task<int> GetPatientTreatmentEntriesCountAsync(int patientId, CancellationToken ct = default)
    {
        return _db.Database
            .SqlQuery<int>($"SELECT clinic_api.fn_get_patient_treatment_entries_count({patientId})")
            .SingleAsync(ct);
    }
}
