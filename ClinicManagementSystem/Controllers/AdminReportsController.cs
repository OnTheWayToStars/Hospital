using ClinicManagementSystem.Models.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;
using OfficeOpenXml.Style;
using System.Drawing;
using System.Text;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminReportsController : Controller
{
    private readonly ClinicContext _db;

    public AdminReportsController(ClinicContext db)
    {
        _db = db;
        ExcelPackage.License.SetNonCommercialPersonal("ClinicApp");
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Главная страница отчётов
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult Index() => View("~/Views/Admin/Reports/Index.cshtml");

    // ══════════════════════════════════════════════════════════════════════
    //  ОТЧЁТ 1: Список пациентов
    // ══════════════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> Patients(DateTime? from, DateTime? to, bool activeOnly = false)
    {
        var q = _db.Patients.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(p => p.AdmissionDate >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(p => p.AdmissionDate <= to.Value.ToUniversalTime());
        if (activeOnly)    q = q.Where(p => p.DischargeDate == null);

        var patients = await q.OrderByDescending(p => p.AdmissionDate).ToListAsync();
        var doctors  = await _db.Doctors.AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.LastName} {d.FirstName}");

        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To   = to?.ToString("yyyy-MM-dd");
        ViewBag.ActiveOnly = activeOnly;
        ViewBag.Doctors    = doctors;
        return View("~/Views/Admin/Reports/Patients.cshtml", patients);
    }

    [HttpGet]
    public async Task<IActionResult> PatientsExcel(DateTime? from, DateTime? to, bool activeOnly = false)
    {
        var q = _db.Patients.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(p => p.AdmissionDate >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(p => p.AdmissionDate <= to.Value.ToUniversalTime());
        if (activeOnly)    q = q.Where(p => p.DischargeDate == null);

        var patients = await q.OrderByDescending(p => p.AdmissionDate).ToListAsync();
        var doctors  = await _db.Doctors.AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.LastName} {d.FirstName}");

        using var pkg = new ExcelPackage();
        var ws = pkg.Workbook.Worksheets.Add("Пациенты");

        string[] headers = ["ID", "Фамилия", "Имя", "Дата рождения", "Телефон", "Диагноз", "Врач", "Дата поступления", "Дата выписки", "Статус"];
        WriteExcelHeader(ws, headers);

        for (int i = 0; i < patients.Count; i++)
        {
            var p = patients[i];
            int row = i + 2;
            ws.Cells[row, 1].Value = p.Id;
            ws.Cells[row, 2].Value = p.LastName;
            ws.Cells[row, 3].Value = p.FirstName;
            ws.Cells[row, 4].Value = p.DateOfBirth.ToString("dd.MM.yyyy");
            ws.Cells[row, 5].Value = p.Phone ?? "—";
            ws.Cells[row, 6].Value = p.Disease ?? "—";
            ws.Cells[row, 7].Value = p.DoctorId.HasValue && doctors.TryGetValue(p.DoctorId.Value, out var dn) ? dn : "—";
            ws.Cells[row, 8].Value = p.AdmissionDate.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            ws.Cells[row, 9].Value = p.DischargeDate.HasValue ? p.DischargeDate.Value.ToLocalTime().ToString("dd.MM.yyyy HH:mm") : "—";
            ws.Cells[row, 10].Value = p.DischargeDate == null ? "Активен" : "Выписан";
        }

        ws.Cells[ws.Dimension.Address].AutoFitColumns();
        FinalizeExcel(ws, patients.Count, headers.Length);

        return ExcelFile(pkg, "patients_report");
    }

    [HttpGet]
    public async Task<IActionResult> PatientsWord(DateTime? from, DateTime? to, bool activeOnly = false)
    {
        var q = _db.Patients.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(p => p.AdmissionDate >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(p => p.AdmissionDate <= to.Value.ToUniversalTime());
        if (activeOnly)    q = q.Where(p => p.DischargeDate == null);

        var patients = await q.OrderByDescending(p => p.AdmissionDate).ToListAsync();
        var doctors  = await _db.Doctors.AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.LastName} {d.FirstName}");

        var html = new StringBuilder();
        html.AppendLine(WordDocHeader("Список пациентов"));
        html.AppendLine($"<p>Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm} | Всего записей: {patients.Count}</p>");
        html.AppendLine("<table border='1' cellspacing='0' cellpadding='4' style='border-collapse:collapse;width:100%'>");
        html.AppendLine("<tr style='background:#4472C4;color:white'><th>ID</th><th>ФИО</th><th>Дата рождения</th><th>Диагноз</th><th>Врач</th><th>Поступление</th><th>Статус</th></tr>");
        foreach (var p in patients)
        {
            var doctor = p.DoctorId.HasValue && doctors.TryGetValue(p.DoctorId.Value, out var dn) ? dn : "—";
            var status = p.DischargeDate == null ? "Активен" : "Выписан";
            html.AppendLine($"<tr><td>{p.Id}</td><td>{p.LastName} {p.FirstName}</td><td>{p.DateOfBirth:dd.MM.yyyy}</td><td>{p.Disease ?? "—"}</td><td>{doctor}</td><td>{p.AdmissionDate.ToLocalTime():dd.MM.yyyy}</td><td>{status}</td></tr>");
        }
        html.AppendLine("</table>");
        html.AppendLine("</body></html>");

        return WordFile(html.ToString(), "patients_report");
    }

    // ══════════════════════════════════════════════════════════════════════
    //  ОТЧЁТ 2: Финансовый (счета и оплаты)
    // ══════════════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> Billing(DateTime? from, DateTime? to)
    {
        var q = _db.Billings.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(b => b.CreatedAt >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(b => b.CreatedAt <= to.Value.ToUniversalTime());

        var billings = await q.OrderByDescending(b => b.CreatedAt).ToListAsync();
        var patients = await _db.Patients.AsNoTracking().ToDictionaryAsync(p => p.Id, p => $"{p.LastName} {p.FirstName}");

        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To   = to?.ToString("yyyy-MM-dd");
        ViewBag.Patients = patients;
        ViewBag.TotalSum = billings.Sum(b => b.Amount);
        ViewBag.PaidSum  = billings.Where(b => b.IsPaid).Sum(b => b.Amount);
        ViewBag.DebtSum  = billings.Where(b => !b.IsPaid).Sum(b => b.Amount);
        return View("~/Views/Admin/Reports/Billing.cshtml", billings);
    }

    [HttpGet]
    public async Task<IActionResult> BillingExcel(DateTime? from, DateTime? to)
    {
        var q = _db.Billings.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(b => b.CreatedAt >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(b => b.CreatedAt <= to.Value.ToUniversalTime());

        var billings = await q.OrderByDescending(b => b.CreatedAt).ToListAsync();
        var patients = await _db.Patients.AsNoTracking().ToDictionaryAsync(p => p.Id, p => $"{p.LastName} {p.FirstName}");

        using var pkg = new ExcelPackage();
        var ws = pkg.Workbook.Worksheets.Add("Счета");

        string[] headers = ["ID", "Пациент", "Сумма", "Оплачен", "Дата создания"];
        WriteExcelHeader(ws, headers);

        for (int i = 0; i < billings.Count; i++)
        {
            var b = billings[i];
            int row = i + 2;
            ws.Cells[row, 1].Value = b.Id;
            ws.Cells[row, 2].Value = patients.TryGetValue(b.PatientId, out var pn) ? pn : "—";
            ws.Cells[row, 3].Value = b.Amount;
            ws.Cells[row, 3].Style.Numberformat.Format = "#,##0.00";
            ws.Cells[row, 4].Value = b.IsPaid ? "Да" : "Нет";
            ws.Cells[row, 5].Value = b.CreatedAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
        }

        // Итоговая строка
        int totalRow = billings.Count + 3;
        ws.Cells[totalRow, 1].Value = "ИТОГО:";
        ws.Cells[totalRow, 3].Value = billings.Sum(b => b.Amount);
        ws.Cells[totalRow, 3].Style.Numberformat.Format = "#,##0.00";
        ws.Cells[totalRow, 3].Style.Font.Bold = true;

        ws.Cells[ws.Dimension.Address].AutoFitColumns();
        FinalizeExcel(ws, billings.Count, headers.Length);

        return ExcelFile(pkg, "billing_report");
    }

    [HttpGet]
    public async Task<IActionResult> BillingWord(DateTime? from, DateTime? to)
    {
        var q = _db.Billings.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(b => b.CreatedAt >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(b => b.CreatedAt <= to.Value.ToUniversalTime());

        var billings = await q.OrderByDescending(b => b.CreatedAt).ToListAsync();
        var patients = await _db.Patients.AsNoTracking().ToDictionaryAsync(p => p.Id, p => $"{p.LastName} {p.FirstName}");

        var html = new StringBuilder();
        html.AppendLine(WordDocHeader("Финансовый отчёт — счета и оплаты"));
        html.AppendLine($"<p>Период: {from?.ToString("dd.MM.yyyy") ?? "начало"} — {to?.ToString("dd.MM.yyyy") ?? "сегодня"}</p>");
        html.AppendLine($"<p>Всего: <b>{billings.Sum(b => b.Amount):N2} руб.</b> | Оплачено: <b>{billings.Where(b => b.IsPaid).Sum(b => b.Amount):N2}</b> | Долг: <b>{billings.Where(b => !b.IsPaid).Sum(b => b.Amount):N2}</b></p>");
        html.AppendLine("<table border='1' cellspacing='0' cellpadding='4' style='border-collapse:collapse;width:100%'>");
        html.AppendLine("<tr style='background:#4472C4;color:white'><th>ID</th><th>Пациент</th><th>Сумма</th><th>Оплачен</th><th>Дата</th></tr>");
        foreach (var b in billings)
        {
            var patient = patients.TryGetValue(b.PatientId, out var pn) ? pn : "—";
            html.AppendLine($"<tr><td>{b.Id}</td><td>{patient}</td><td>{b.Amount:N2}</td><td>{(b.IsPaid ? "Да" : "Нет")}</td><td>{b.CreatedAt.ToLocalTime():dd.MM.yyyy}</td></tr>");
        }
        html.AppendLine("</table></body></html>");

        return WordFile(html.ToString(), "billing_report");
    }

    // ══════════════════════════════════════════════════════════════════════
    //  ОТЧЁТ 3: Назначения (Appointments)
    // ══════════════════════════════════════════════════════════════════════
    [HttpGet]
    public async Task<IActionResult> Appointments(DateTime? from, DateTime? to, string? status)
    {
        var q = _db.Appointments.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(a => a.ScheduledAt >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(a => a.ScheduledAt <= to.Value.ToUniversalTime());
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status == status);

        var appts   = await q.OrderByDescending(a => a.ScheduledAt).ToListAsync();
        var patients = await _db.Patients.AsNoTracking().ToDictionaryAsync(p => p.Id, p => $"{p.LastName} {p.FirstName}");
        var doctors  = await _db.Doctors.AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.LastName} {d.FirstName}");

        ViewBag.From = from?.ToString("yyyy-MM-dd");
        ViewBag.To   = to?.ToString("yyyy-MM-dd");
        ViewBag.Status   = status;
        ViewBag.Patients = patients;
        ViewBag.Doctors  = doctors;
        return View("~/Views/Admin/Reports/Appointments.cshtml", appts);
    }

    [HttpGet]
    public async Task<IActionResult> AppointmentsExcel(DateTime? from, DateTime? to, string? status)
    {
        var q = _db.Appointments.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(a => a.ScheduledAt >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(a => a.ScheduledAt <= to.Value.ToUniversalTime());
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status == status);

        var appts    = await q.OrderByDescending(a => a.ScheduledAt).ToListAsync();
        var patients = await _db.Patients.AsNoTracking().ToDictionaryAsync(p => p.Id, p => $"{p.LastName} {p.FirstName}");
        var doctors  = await _db.Doctors.AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.LastName} {d.FirstName}");

        using var pkg = new ExcelPackage();
        var ws = pkg.Workbook.Worksheets.Add("Назначения");

        string[] headers = ["ID", "Пациент", "Врач", "Дата и время", "Статус"];
        WriteExcelHeader(ws, headers);

        for (int i = 0; i < appts.Count; i++)
        {
            var a = appts[i];
            int row = i + 2;
            ws.Cells[row, 1].Value = a.Id;
            ws.Cells[row, 2].Value = patients.TryGetValue(a.PatientId, out var pn) ? pn : "—";
            ws.Cells[row, 3].Value = doctors.TryGetValue(a.DoctorId, out var dn) ? dn : "—";
            ws.Cells[row, 4].Value = a.ScheduledAt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            ws.Cells[row, 5].Value = a.Status;
        }

        ws.Cells[ws.Dimension.Address].AutoFitColumns();
        FinalizeExcel(ws, appts.Count, headers.Length);

        return ExcelFile(pkg, "appointments_report");
    }

    [HttpGet]
    public async Task<IActionResult> AppointmentsWord(DateTime? from, DateTime? to, string? status)
    {
        var q = _db.Appointments.AsNoTracking().AsQueryable();
        if (from.HasValue) q = q.Where(a => a.ScheduledAt >= from.Value.ToUniversalTime());
        if (to.HasValue)   q = q.Where(a => a.ScheduledAt <= to.Value.ToUniversalTime());
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(a => a.Status == status);

        var appts    = await q.OrderByDescending(a => a.ScheduledAt).ToListAsync();
        var patients = await _db.Patients.AsNoTracking().ToDictionaryAsync(p => p.Id, p => $"{p.LastName} {p.FirstName}");
        var doctors  = await _db.Doctors.AsNoTracking().ToDictionaryAsync(d => d.Id, d => $"{d.LastName} {d.FirstName}");

        var html = new StringBuilder();
        html.AppendLine(WordDocHeader("Отчёт по назначениям"));
        html.AppendLine($"<p>Дата формирования: {DateTime.Now:dd.MM.yyyy HH:mm} | Всего записей: {appts.Count}</p>");
        html.AppendLine("<table border='1' cellspacing='0' cellpadding='4' style='border-collapse:collapse;width:100%'>");
        html.AppendLine("<tr style='background:#4472C4;color:white'><th>ID</th><th>Пациент</th><th>Врач</th><th>Дата/время</th><th>Статус</th></tr>");
        foreach (var a in appts)
        {
            var patient = patients.TryGetValue(a.PatientId, out var pn) ? pn : "—";
            var doctor  = doctors.TryGetValue(a.DoctorId, out var dn) ? dn : "—";
            html.AppendLine($"<tr><td>{a.Id}</td><td>{patient}</td><td>{doctor}</td><td>{a.ScheduledAt.ToLocalTime():dd.MM.yyyy HH:mm}</td><td>{a.Status}</td></tr>");
        }
        html.AppendLine("</table></body></html>");

        return WordFile(html.ToString(), "appointments_report");
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Вспомогательные методы
    // ──────────────────────────────────────────────────────────────────────
    private static void WriteExcelHeader(ExcelWorksheet ws, string[] headers)
    {
        for (int i = 0; i < headers.Length; i++)
        {
            ws.Cells[1, i + 1].Value = headers[i];
            ws.Cells[1, i + 1].Style.Font.Bold = true;
            ws.Cells[1, i + 1].Style.Fill.PatternType = ExcelFillStyle.Solid;
            ws.Cells[1, i + 1].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(68, 114, 196));
            ws.Cells[1, i + 1].Style.Font.Color.SetColor(Color.White);
        }
    }

    private static void FinalizeExcel(ExcelWorksheet ws, int dataRows, int cols)
    {
        var dataRange = ws.Cells[2, 1, dataRows + 1, cols];
        for (int r = 2; r <= dataRows + 1; r++)
        {
            if (r % 2 == 0)
            {
                ws.Cells[r, 1, r, cols].Style.Fill.PatternType = ExcelFillStyle.Solid;
                ws.Cells[r, 1, r, cols].Style.Fill.BackgroundColor.SetColor(Color.FromArgb(242, 242, 242));
            }
        }
        ws.Cells[1, 1, dataRows + 1, cols].Style.Border.BorderAround(ExcelBorderStyle.Thin);
    }

    private FileContentResult ExcelFile(ExcelPackage pkg, string name)
    {
        var bytes = pkg.GetAsByteArray();
        return File(bytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"{name}_{DateTime.Now:yyyyMMdd_HHmm}.xlsx");
    }

    private static string WordDocHeader(string title) =>
        $$"""
        <html xmlns:o='urn:schemas-microsoft-com:office:office'
              xmlns:w='urn:schemas-microsoft-com:office:word'
              xmlns='http://www.w3.org/TR/REC-html40'>
        <head><meta charset='UTF-8'>
        <style>
            body { font-family: Calibri, Arial; font-size: 11pt; }
            h1   { font-size: 14pt; color: #1F3864; }
            table { border-collapse: collapse; width: 100%; font-size: 10pt; }
            th,td { border: 1px solid #999; padding: 4px 6px; }
        </style></head>
        <body>
        <h1>{{title}}</h1>
        """;

    private FileContentResult WordFile(string html, string name)
    {
        var bytes = Encoding.UTF8.GetBytes(html);
        return File(bytes, "application/msword",
            $"{name}_{DateTime.Now:yyyyMMdd_HHmm}.doc");
    }
}
