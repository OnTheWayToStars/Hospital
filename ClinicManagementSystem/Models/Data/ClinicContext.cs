using System.Security.Claims;
using ClinicManagementSystem.Models.Entities;
using ClinicManagementSystem.Models.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ClinicManagementSystem.Models.Data;

public class ClinicContext : IdentityDbContext<ApplicationUser>
{
    private readonly IHttpContextAccessor? _http;

    public ClinicContext(DbContextOptions<ClinicContext> options, IHttpContextAccessor? http = null)
        : base(options)
    {
        _http = http;
    }

    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Doctor> Doctors => Set<Doctor>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Appointment> Appointments => Set<Appointment>();
    public DbSet<MedicalRecord> MedicalRecords => Set<MedicalRecord>();
    public DbSet<PatientDiagnosis> PatientDiagnoses => Set<PatientDiagnosis>();
    public DbSet<Prescription> Prescriptions => Set<Prescription>();
    public DbSet<Medication> Medications => Set<Medication>();
    public DbSet<Supplier> Suppliers => Set<Supplier>();
    public DbSet<TestType> TestTypes => Set<TestType>();
    public DbSet<LabTest> LabTests => Set<LabTest>();
    public DbSet<Billing> Billings => Set<Billing>();
    public DbSet<ClinicUser> ClinicUsers => Set<ClinicUser>();
    public DbSet<AuditLog> AuditLog => Set<AuditLog>();
    public DbSet<TreatmentEntry> TreatmentEntries => Set<TreatmentEntry>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Patient>().ToTable("Patients");
        builder.Entity<Doctor>().ToTable("Doctors");
        builder.Entity<Department>().ToTable("Departments");
        builder.Entity<Appointment>().ToTable("Appointments");
        builder.Entity<MedicalRecord>().ToTable("Medical_Records");
        builder.Entity<PatientDiagnosis>().ToTable("Patient_Diagnoses");
        builder.Entity<Prescription>().ToTable("Prescriptions");
        builder.Entity<Medication>().ToTable("Medications");
        builder.Entity<Supplier>().ToTable("Suppliers");
        builder.Entity<TestType>().ToTable("Test_Types");
        builder.Entity<LabTest>().ToTable("Lab_Tests");
        builder.Entity<Billing>().ToTable("Billings");
        builder.Entity<ClinicUser>().ToTable("Users");
        builder.Entity<AuditLog>().ToTable("Audit_Log");
        builder.Entity<TreatmentEntry>().ToTable("TreatmentEntries");
    }

    public override async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        var trackedEntries = ChangeTracker.Entries()
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified || e.State == EntityState.Deleted)
            .Where(e => e.Entity.GetType() != typeof(AuditLog))
            .ToList();

        if (trackedEntries.Count > 0)
        {
            var userId = _http?.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

            foreach (var entry in trackedEntries)
            {
                var action = entry.State switch
                {
                    EntityState.Added    => "Create",
                    EntityState.Modified => "Update",
                    EntityState.Deleted  => "Delete",
                    _                   => "Unknown"
                };

                var entityName = entry.Entity.GetType().Name;
                var entityId   = TryGetPrimaryKey(entry);
                var details    = BuildDetails(entry);

                AuditLog.Add(new AuditLog
                {
                    Action      = action,
                    EntityName  = entityName,
                    EntityId    = entityId,
                    Details     = details,
                    ActorUserId = userId,
                    AtUtc       = DateTime.UtcNow
                });
            }
        }

        return await base.SaveChangesAsync(ct);
    }

    private static string? TryGetPrimaryKey(EntityEntry entry)
    {
        try
        {
            var key = entry.Metadata.FindPrimaryKey();
            if (key is null) return null;
            var values = key.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString());
            return string.Join(",", values);
        }
        catch { return null; }
    }

    private static string? BuildDetails(EntityEntry entry)
    {
        try
        {
            if (entry.State == EntityState.Added)
            {
                var props = entry.Properties
                    .Where(p => p.CurrentValue != null)
                    .Select(p => $"{p.Metadata.Name}={p.CurrentValue}");
                return string.Join("; ", props).Truncate(3900);
            }
            if (entry.State == EntityState.Modified)
            {
                var changed = entry.Properties
                    .Where(p => p.IsModified)
                    .Select(p => $"{p.Metadata.Name}: {p.OriginalValue} → {p.CurrentValue}");
                return string.Join("; ", changed).Truncate(3900);
            }
            return null;
        }
        catch { return null; }
    }
}

file static class StringExtensions
{
    public static string Truncate(this string s, int max) =>
        s.Length <= max ? s : s[..max] + "…";
}
