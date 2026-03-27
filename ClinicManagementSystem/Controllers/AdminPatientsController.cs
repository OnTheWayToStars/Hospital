using System.Globalization;
using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminPatientsController : Controller
{
    private readonly ClinicContext _db;

    public AdminPatientsController(ClinicContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index(string? q, bool? activeOnly)
    {
        var patients = _db.Patients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(q))
        {
            q = q.Trim();
            patients = patients.Where(p =>
                p.FirstName.Contains(q) || p.LastName.Contains(q) || (p.Disease != null && p.Disease.Contains(q)));
        }

        if (activeOnly == true)
            patients = patients.Where(p => p.DischargeDate == null);

        var list = await patients
            .OrderByDescending(p => p.AdmissionDate)
            .Take(2000)
            .ToListAsync();

        var doctors = await _db.Doctors.ToListAsync();
        ViewBag.DoctorNames = doctors.ToDictionary(d => d.Id, d => $"{d.LastName} {d.FirstName}");
        ViewBag.Q = q;
        ViewBag.ActiveOnly = activeOnly;

        return View("~/Views/Admin/Patients/Index.cshtml", list);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Discharge(int id)
    {
        var patient = await _db.Patients.FindAsync(id);
        if (patient is null) return NotFound();

        patient.DischargeDate = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        TempData["toast"] = $"Пациент {patient.LastName} {patient.FirstName} выписан.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Delete(int id)
    {
        var patient = await _db.Patients.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (patient is null) return NotFound();
        return View("~/Views/Admin/Patients/Delete.cshtml", patient);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var patient = await _db.Patients.FindAsync(id);
        if (patient is null) return NotFound();

        _db.Patients.Remove(patient);
        await _db.SaveChangesAsync();

        TempData["toast"] = "Пациент удалён";
        return RedirectToAction(nameof(Index));
    }

    private static bool TryParseDateOnly(string? s, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(s)) return false;
        if (DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out date))
            return true;
        if (DateOnly.TryParseExact(s, "dd.MM.yyyy", CultureInfo.GetCultureInfo("ru-RU"), DateTimeStyles.None, out date))
            return true;
        return DateOnly.TryParse(s, out date);
    }
}
