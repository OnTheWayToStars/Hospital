using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Entities;
using ClinicManagementSystem.Models.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ClinicContext _db;

    public AdminController(ClinicContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var vm = new DashboardViewModel
        {
            DoctorsTotal = await _db.Doctors.CountAsync(),
            ActivePatientsTotal = await _db.Patients.CountAsync(p => p.DischargeDate == null && p.AdmissionDate != default),
            Doctors = await _db.Doctors.OrderBy(d => d.LastName).ToListAsync()
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdmitPatient(PatientAdmitViewModel form)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Проверьте заполнение формы.";
            return RedirectToAction(nameof(Dashboard));
        }

        var admission = form.AdmissionDate == default
            ? DateTime.UtcNow
            : DateTime.SpecifyKind(form.AdmissionDate, DateTimeKind.Utc);

        var patient = new Patient
        {
            FirstName = form.FirstName,
            LastName = form.LastName,
            DateOfBirth = form.DateOfBirth,
            Phone = form.Phone,
            Disease = form.Disease,
            DoctorId = form.DoctorId,
            AdmissionDate = admission
        };

        _db.Patients.Add(patient);
        await _db.SaveChangesAsync();

        TempData["Toast"] = $"Пациент {patient.FirstName} {patient.LastName} добавлен.";
        return RedirectToAction(nameof(Dashboard));
    }
}
