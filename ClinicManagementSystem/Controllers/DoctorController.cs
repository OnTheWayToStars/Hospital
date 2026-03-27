using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Entities;
using ClinicManagementSystem.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Doctor")]
public class DoctorController : Controller
{
    private readonly ClinicContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public DoctorController(ClinicContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Dashboard()
    {
        var user = await _userManager.GetUserAsync(User);
        var doctorId = user?.DoctorId;

        if (doctorId is null)
        {
            ViewBag.Patients = new List<Patient>();
            ViewBag.TreatmentEntries = new List<TreatmentEntry>();
            ViewBag.DoctorId = (int?)null;
            return View();
        }

        var patients = await _db.Patients
            .Where(p => p.DoctorId == doctorId)
            .OrderBy(p => p.LastName)
            .ToListAsync();

        var entries = await _db.TreatmentEntries
            .Where(t => t.DoctorId == doctorId)
            .OrderByDescending(t => t.Date)
            .Take(50)
            .ToListAsync();

        // Словарь пациент Id -> имя для журнала
        var patientNames = patients.ToDictionary(p => p.Id, p => $"{p.LastName} {p.FirstName}");

        ViewBag.Patients = patients;
        ViewBag.TreatmentEntries = entries;
        ViewBag.PatientNames = patientNames;
        ViewBag.DoctorId = doctorId;

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddTreatmentEntry(int patientId, string notes)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user?.DoctorId is null)
            return RedirectToAction(nameof(Dashboard));

        if (!string.IsNullOrWhiteSpace(notes))
        {
            _db.TreatmentEntries.Add(new TreatmentEntry
            {
                PatientId = patientId,
                DoctorId = user.DoctorId.Value,
                Date = DateTime.UtcNow,
                Notes = notes.Trim()
            });
            await _db.SaveChangesAsync();
            TempData["Toast"] = "Запись добавлена в журнал.";
        }

        return RedirectToAction(nameof(Dashboard));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DischargePatient(int patientId)
    {
        var user = await _userManager.GetUserAsync(User);
        var patient = await _db.Patients.FindAsync(patientId);

        if (patient is not null && patient.DoctorId == user?.DoctorId)
        {
            patient.DischargeDate = DateTime.UtcNow;
            await _db.SaveChangesAsync();
            TempData["Toast"] = $"Пациент {patient.LastName} {patient.FirstName} выписан.";
        }

        return RedirectToAction(nameof(Dashboard));
    }
}
