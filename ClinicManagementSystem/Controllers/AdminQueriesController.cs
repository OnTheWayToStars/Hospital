using ClinicManagementSystem.Models.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicManagementSystem.Controllers;

[Authorize(Roles = "Admin")]
public class AdminQueriesController : Controller
{
    private readonly ClinicContext _db;

    public AdminQueriesController(ClinicContext db) => _db = db;

    // ──────────────────────────────────────────────────────────────────────
    //  Главная страница — выбор запроса
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public IActionResult Index() => View("~/Views/Admin/Queries/Index.cshtml");

    // ──────────────────────────────────────────────────────────────────────
    //  1. Активные пациенты с именем лечащего врача и отделением
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> ActivePatientsWithDoctors()
    {
        var rows = await (
            from p in _db.Patients
            where p.DischargeDate == null
            join d in _db.Doctors on p.DoctorId equals d.Id into dj
            from d in dj.DefaultIfEmpty()
            join dept in _db.Departments on d.DepartmentId equals dept.Id into deptj
            from dept in deptj.DefaultIfEmpty()
            orderby p.AdmissionDate descending
            select new
            {
                PatientId    = p.Id,
                Patient      = p.LastName + " " + p.FirstName,
                p.DateOfBirth,
                p.Disease,
                p.AdmissionDate,
                Doctor       = d != null ? d.LastName + " " + d.FirstName : "—",
                Specialty    = d != null ? d.Specialty : "—",
                Department   = dept != null ? dept.Name : "—"
            }
        ).ToListAsync();

        ViewBag.Title       = "1. Активные пациенты с лечащим врачом и отделением";
        ViewBag.Description = "Все госпитализированные пациенты (без даты выписки) с информацией о враче и отделении.";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  2. Врачи с количеством активных пациентов
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> DoctorsPatientCount()
    {
        var rows = await (
            from d in _db.Doctors
            join dept in _db.Departments on d.DepartmentId equals dept.Id into deptj
            from dept in deptj.DefaultIfEmpty()
            let active = _db.Patients.Count(p => p.DoctorId == d.Id && p.DischargeDate == null)
            let total  = _db.Patients.Count(p => p.DoctorId == d.Id)
            orderby active descending
            select new
            {
                DoctorId   = d.Id,
                Doctor     = d.LastName + " " + d.FirstName,
                d.Specialty,
                Department = dept != null ? dept.Name : "—",
                ActivePatients = active,
                TotalPatients  = total
            }
        ).ToListAsync();

        ViewBag.Title       = "2. Врачи с количеством пациентов";
        ViewBag.Description = "Список врачей с числом активных и всех пациентов за всё время.";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  3. Сводка по счетам: сумма, оплачено/не оплачено
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> BillingSummary()
    {
        var rows = await (
            from p in _db.Patients
            join b in _db.Billings on p.Id equals b.PatientId into bj
            from b in bj.DefaultIfEmpty()
            group b by new { p.Id, Name = p.LastName + " " + p.FirstName } into g
            orderby g.Sum(b => b != null ? b.Amount : 0) descending
            select new
            {
                PatientId   = g.Key.Id,
                Patient     = g.Key.Name,
                TotalAmount = g.Sum(b => b != null ? b.Amount : 0),
                PaidAmount  = g.Where(b => b != null && b.IsPaid).Sum(b => b!.Amount),
                DebtAmount  = g.Where(b => b != null && !b.IsPaid).Sum(b => b!.Amount),
                BillCount   = g.Count(b => b != null)
            }
        ).ToListAsync();

        ViewBag.Title       = "3. Сводка по счетам пациентов";
        ViewBag.Description = "Итоговая сумма, оплаченная и задолженность по каждому пациенту.";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  4. Статистика назначений по статусам и врачам
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> AppointmentStats()
    {
        var rows = await (
            from d in _db.Doctors
            join a in _db.Appointments on d.Id equals a.DoctorId into aj
            from a in aj.DefaultIfEmpty()
            group a by new { d.Id, Name = d.LastName + " " + d.FirstName, d.Specialty } into g
            orderby g.Count() descending
            select new
            {
                DoctorId    = g.Key.Id,
                Doctor      = g.Key.Name,
                g.Key.Specialty,
                Total       = g.Count(a => a != null),
                Scheduled   = g.Count(a => a != null && a.Status == "scheduled"),
                Confirmed   = g.Count(a => a != null && a.Status == "confirmed"),
                Completed   = g.Count(a => a != null && a.Status == "completed"),
                Cancelled   = g.Count(a => a != null && a.Status == "cancelled")
            }
        ).ToListAsync();

        ViewBag.Title       = "4. Назначения по врачам и статусам";
        ViewBag.Description = "Количество визитов по каждому врачу с разбивкой по статусу.";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  5. Лабораторные тесты за период (параметр: дней назад)
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> LabTests(int days = 30)
    {
        if (days <= 0) days = 30;
        var cutoff = DateTime.UtcNow.AddDays(-days);

        var rows = await (
            from lt in _db.LabTests
            where lt.TestedAt >= cutoff
            join p  in _db.Patients  on lt.PatientId  equals p.Id
            join tt in _db.TestTypes on lt.TestTypeId equals tt.Id
            orderby lt.TestedAt descending
            select new
            {
                TestId  = lt.Id,
                Patient = p.LastName + " " + p.FirstName,
                TestType = tt.Name,
                lt.TestedAt,
                Result  = lt.Result ?? "—"
            }
        ).ToListAsync();

        ViewBag.Title       = $"5. Лабораторные тесты за последние {days} дней";
        ViewBag.Description = $"Все лабораторные тесты с {cutoff:dd.MM.yyyy} по сегодня.";
        ViewBag.Params = new Dictionary<string, string> { ["days"] = days.ToString() };
        ViewBag.Action = "LabTests";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  6. Пациенты с несколькими диагнозами
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> PatientsMultipleDiagnoses(int minDiagnoses = 2)
    {
        if (minDiagnoses < 1) minDiagnoses = 1;

        var rows = await (
            from pd in _db.PatientDiagnoses
            group pd by pd.PatientId into g
            where g.Count() >= minDiagnoses
            join p in _db.Patients on g.Key equals p.Id
            orderby g.Count() descending
            select new
            {
                PatientId     = p.Id,
                Patient       = p.LastName + " " + p.FirstName,
                DiagnosesCount = g.Count(),
                Admitted      = p.AdmissionDate,
                IsActive      = p.DischargeDate == null
            }
        ).ToListAsync();

        ViewBag.Title       = $"6. Пациенты с ≥ {minDiagnoses} диагнозами";
        ViewBag.Description = "Пациенты, имеющие несколько диагнозов в системе.";
        ViewBag.Params = new Dictionary<string, string> { ["minDiagnoses"] = minDiagnoses.ToString() };
        ViewBag.Action = "PatientsMultipleDiagnoses";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  7. Самые часто назначаемые медикаменты
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> TopMedications(int top = 10)
    {
        if (top <= 0) top = 10;

        var rows = await (
            from pr in _db.Prescriptions
            group pr by pr.MedicationId into g
            join m in _db.Medications on g.Key equals m.Id
            orderby g.Count() descending
            select new
            {
                MedicationId  = m.Id,
                Medication    = m.Name,
                PrescribedTimes = g.Count()
            }
        ).Take(top).ToListAsync();

        ViewBag.Title       = $"7. Топ-{top} назначаемых медикаментов";
        ViewBag.Description = "Самые часто выписываемые препараты по всем рецептам.";
        ViewBag.Params = new Dictionary<string, string> { ["top"] = top.ToString() };
        ViewBag.Action = "TopMedications";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  8. Врачи и сотрудники по отделениям
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> DoctorsByDepartment()
    {
        var rows = await (
            from dept in _db.Departments
            join d in _db.Doctors on dept.Id equals d.DepartmentId into dj
            from d in dj.DefaultIfEmpty()
            orderby dept.Name, d.LastName
            select new
            {
                DepartmentId = dept.Id,
                Department   = dept.Name,
                DoctorId     = d != null ? (int?)d.Id : null,
                Doctor       = d != null ? d.LastName + " " + d.FirstName : "—",
                Specialty    = d != null ? d.Specialty : "—"
            }
        ).ToListAsync();

        ViewBag.Title       = "8. Врачи по отделениям";
        ViewBag.Description = "Полный список врачей, сгруппированных по отделениям клиники.";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  9. Неоплаченные счета (задолженности по пациентам)
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> UnpaidBillings()
    {
        var rows = await (
            from b in _db.Billings
            where !b.IsPaid
            join p in _db.Patients on b.PatientId equals p.Id
            orderby b.CreatedAt descending
            select new
            {
                BillingId  = b.Id,
                Patient    = p.LastName + " " + p.FirstName,
                Amount     = b.Amount,
                CreatedAt  = b.CreatedAt,
                DaysAgo    = (int)(DateTime.UtcNow - b.CreatedAt).TotalDays,
                IsActive   = p.DischargeDate == null
            }
        ).ToListAsync();

        ViewBag.Title       = "9. Неоплаченные счета (задолженности)";
        ViewBag.Description = "Счета, по которым ещё не получена оплата. Отсортированы по дате создания.";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  10. Статистика поступлений пациентов по месяцам
    // ──────────────────────────────────────────────────────────────────────
    [HttpGet]
    public async Task<IActionResult> AdmissionsPerMonth(int months = 12)
    {
        if (months <= 0) months = 12;
        var cutoff = DateTime.UtcNow.AddMonths(-months);

        var rows = await (
            from p in _db.Patients
            where p.AdmissionDate >= cutoff
            group p by new { p.AdmissionDate.Year, p.AdmissionDate.Month } into g
            orderby g.Key.Year, g.Key.Month
            select new
            {
                Year      = g.Key.Year,
                Month     = g.Key.Month,
                Admitted  = g.Count(),
                Discharged = g.Count(p => p.DischargeDate != null)
            }
        ).ToListAsync();

        ViewBag.Title       = $"10. Поступления пациентов за последние {months} мес.";
        ViewBag.Description = "Количество поступивших и выписанных пациентов по месяцам.";
        ViewBag.Params = new Dictionary<string, string> { ["months"] = months.ToString() };
        ViewBag.Action = "AdmissionsPerMonth";
        return View("~/Views/Admin/Queries/Result.cshtml", ToTable(rows));
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Вспомогательный метод: анонимный список → (headers, rows)
    // ──────────────────────────────────────────────────────────────────────
    private static (List<string> Headers, List<List<string>> Rows) ToTable<T>(List<T> data)
    {
        var props   = typeof(T).GetProperties();
        var headers = props.Select(p => p.Name).ToList();
        var rows    = data.Select(item =>
            props.Select(p =>
            {
                var val = p.GetValue(item);
                return val switch
                {
                    DateTime dt  => dt.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
                    DateOnly d   => d.ToString("dd.MM.yyyy"),
                    decimal dec  => dec.ToString("N2"),
                    bool b       => b ? "Да" : "Нет",
                    null         => "—",
                    _            => val.ToString() ?? "—"
                };
            }).ToList()
        ).ToList();
        return (headers, rows);
    }
}
