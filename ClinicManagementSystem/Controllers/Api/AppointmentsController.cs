using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers.Api;

[ApiController]
[Route("api/appointments")]
[Authorize]
public class AppointmentsController : ControllerBase
{
    private readonly ClinicContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AppointmentsController(ClinicContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    [HttpGet("mine")]
    public async Task<IActionResult> Mine()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null) return Unauthorized();

        var q = _db.Appointments.AsNoTracking();

        if (User.IsInRole("Admin"))
        {
            // no filter
        }
        else if (User.IsInRole("Doctor"))
        {
            if (user.DoctorId is null) return Ok(Array.Empty<object>());
            q = q.Where(a => a.DoctorId == user.DoctorId);
        }
        else
        {
            return Forbid();
        }

        var list = await q
            .OrderByDescending(a => a.ScheduledAt)
            .Take(200)
            .Select(a => new
            {
                a.Id,
                a.PatientId,
                a.DoctorId,
                a.ScheduledAt,
                a.Status
            })
            .ToListAsync();

        return Ok(list);
    }
}
