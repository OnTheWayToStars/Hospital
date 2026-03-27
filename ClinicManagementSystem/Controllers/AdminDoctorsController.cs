using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminDoctorsController : Controller
{
    private readonly ClinicContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminDoctorsController(ClinicContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var doctors = await _db.Doctors.OrderBy(d => d.LastName).ThenBy(d => d.FirstName).ToListAsync();

        // Получаем email каждого врача через DoctorId
        var users = await _userManager.Users
            .Where(u => u.DoctorId != null)
            .ToListAsync();

        var emailByDoctorId = users.ToDictionary(u => u.DoctorId!.Value, u => u.Email ?? "—");

        // Количество активных пациентов у каждого врача
        var activeCounts = await _db.Patients
            .Where(p => p.DoctorId != null && p.DischargeDate == null)
            .GroupBy(p => p.DoctorId!.Value)
            .Select(g => new { DoctorId = g.Key, Count = g.Count() })
            .ToListAsync();
        var countByDoctor = activeCounts.ToDictionary(x => x.DoctorId, x => x.Count);

        ViewBag.EmailByDoctorId = emailByDoctorId;
        ViewBag.ActivePatientsByDoctor = countByDoctor;

        return View("~/Views/Admin/Doctors/Index.cshtml", doctors);
    }
}
