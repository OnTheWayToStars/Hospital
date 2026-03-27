using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminBackupController : Controller
{
    private readonly BackupService _backup;
    private readonly IAuditService _audit;

    public AdminBackupController(BackupService backup, IAuditService audit)
    {
        _backup = backup;
        _audit  = audit;
    }

    [HttpGet]
    public IActionResult Index()
    {
        var files = _backup.GetBackupFiles().ToList();
        return View("~/Views/Admin/Backup/Index.cshtml", files);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create()
    {
        var (success, fileName, message) = await _backup.CreateBackupAsync();

        await _audit.LogAsync(
            action:     success ? "BackupCreate" : "BackupCreateFailed",
            entityName: "Database",
            details:    message
        );

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Restore(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            TempData["Error"] = "Файл не выбран.";
            return RedirectToAction(nameof(Index));
        }

        var (success, message) = await _backup.RestoreBackupAsync(fileName);

        await _audit.LogAsync(
            action:     success ? "BackupRestore" : "BackupRestoreFailed",
            entityName: "Database",
            entityId:   fileName,
            details:    message
        );

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(string fileName)
    {
        var deleted = _backup.DeleteBackup(fileName);
        TempData[deleted ? "Success" : "Error"] = deleted
            ? $"Файл {fileName} удалён."
            : "Файл не найден.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult Download(string fileName)
    {
        var dir  = Path.Combine(Directory.GetCurrentDirectory(), "Backups");
        var file = Path.Combine(dir, Path.GetFileName(fileName));
        if (!System.IO.File.Exists(file)) return NotFound();
        return PhysicalFile(file, "application/octet-stream", Path.GetFileName(file));
    }
}
