using System.Security.Claims;
using ClinicManagementSystem.Models.Data;
using ClinicManagementSystem.Models.Entities;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Services;

public class AuditService : IAuditService
{
    private readonly IDbContextFactory<ClinicContext> _factory;
    private readonly IHttpContextAccessor _http;

    public AuditService(IDbContextFactory<ClinicContext> factory, IHttpContextAccessor http)
    {
        _factory = factory;
        _http = http;
    }

    public async Task LogAsync(string action, string entityName, string? entityId = null, string? details = null)
    {
        var userId = _http.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);
        await using var db = await _factory.CreateDbContextAsync();
        db.AuditLog.Add(new AuditLog
        {
            Action     = action,
            EntityName = entityName,
            EntityId   = entityId,
            Details    = details,
            ActorUserId = userId,
            AtUtc      = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
    }
}
