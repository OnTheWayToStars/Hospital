using ClinicManagementSystem.Models.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminAuditController : Controller
{
    private readonly ClinicContext _db;

    public AdminAuditController(ClinicContext db) => _db = db;

    [HttpGet]
    public async Task<IActionResult> Index(
        string? actor,
        string? action,
        string? entity,
        DateTime? from,
        DateTime? to)
    {
        var q = _db.AuditLog.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(actor))
            q = q.Where(a => a.ActorUserId != null && a.ActorUserId.Contains(actor));
        if (!string.IsNullOrWhiteSpace(action))
            q = q.Where(a => a.Action.Contains(action));
        if (!string.IsNullOrWhiteSpace(entity))
            q = q.Where(a => a.EntityName.Contains(entity));
        if (from.HasValue)
            q = q.Where(a => a.AtUtc >= from.Value.ToUniversalTime());
        if (to.HasValue)
            q = q.Where(a => a.AtUtc <= to.Value.ToUniversalTime().AddDays(1));

        var list = await q.OrderByDescending(a => a.AtUtc).Take(5000).ToListAsync();

        ViewBag.Actor  = actor;
        ViewBag.Action = action;
        ViewBag.Entity = entity;
        ViewBag.From   = from?.ToString("yyyy-MM-dd");
        ViewBag.To     = to?.ToString("yyyy-MM-dd");

        return View("~/Views/Admin/Audit/Index.cshtml", list);
    }
}
