using System.Diagnostics;
using System.Text.RegularExpressions;

namespace ClinicManagementSystem.Services;

public class BackupService
{
    private readonly IConfiguration _cfg;
    private readonly ILogger<BackupService> _logger;
    private readonly string _backupDir;

    public BackupService(IConfiguration cfg, ILogger<BackupService> logger, IWebHostEnvironment env)
    {
        _cfg    = cfg;
        _logger = logger;
        _backupDir = Path.Combine(env.ContentRootPath, "Backups");
        Directory.CreateDirectory(_backupDir);
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Создать резервную копию
    // ──────────────────────────────────────────────────────────────────────
    public async Task<(bool Success, string FileName, string Message)> CreateBackupAsync()
    {
        var conn   = ParseConnectionString(_cfg.GetConnectionString("Clinic") ?? "");
        var stamp  = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var file   = Path.Combine(_backupDir, $"clinic_backup_{stamp}.sql");

        var pgDump = FindPgDump();
        if (pgDump is null)
            return (false, "", "pg_dump не найден. Убедитесь, что PostgreSQL установлен и добавлен в PATH.");

        var psi = new ProcessStartInfo(pgDump)
        {
            Arguments              = $"-h {conn.Host} -p {conn.Port} -U {conn.User} -d {conn.Database} -F p -f \"{file}\"",
            RedirectStandardError  = true,
            RedirectStandardOutput = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };
        psi.EnvironmentVariables["PGPASSWORD"] = conn.Password;

        try
        {
            using var proc = Process.Start(psi)!;
            var stderr = await proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync();

            if (proc.ExitCode != 0)
            {
                _logger.LogError("pg_dump failed: {Err}", stderr);
                return (false, "", $"pg_dump завершился с ошибкой: {stderr}");
            }

            _logger.LogInformation("Backup created: {File}", file);
            return (true, Path.GetFileName(file), "Резервная копия успешно создана.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Backup exception");
            return (false, "", $"Ошибка при создании резервной копии: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Восстановить из файла
    // ──────────────────────────────────────────────────────────────────────
    public async Task<(bool Success, string Message)> RestoreBackupAsync(string fileName)
    {
        var file = Path.Combine(_backupDir, Path.GetFileName(fileName));
        if (!System.IO.File.Exists(file))
            return (false, "Файл резервной копии не найден.");

        var conn  = ParseConnectionString(_cfg.GetConnectionString("Clinic") ?? "");
        var psql  = FindPsql();
        if (psql is null)
            return (false, "psql не найден. Убедитесь, что PostgreSQL установлен и добавлен в PATH.");

        var psi = new ProcessStartInfo(psql)
        {
            Arguments              = $"-h {conn.Host} -p {conn.Port} -U {conn.User} -d {conn.Database} -f \"{file}\"",
            RedirectStandardError  = true,
            RedirectStandardOutput = true,
            UseShellExecute        = false,
            CreateNoWindow         = true
        };
        psi.EnvironmentVariables["PGPASSWORD"] = conn.Password;

        try
        {
            using var proc = Process.Start(psi)!;
            var stderr = await proc.StandardError.ReadToEndAsync();
            await proc.WaitForExitAsync();

            if (proc.ExitCode != 0)
            {
                _logger.LogError("psql restore failed: {Err}", stderr);
                return (false, $"psql завершился с ошибкой: {stderr}");
            }

            _logger.LogInformation("Restored from: {File}", file);
            return (true, "База данных успешно восстановлена из резервной копии.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Restore exception");
            return (false, $"Ошибка при восстановлении: {ex.Message}");
        }
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Получить список файлов резервных копий
    // ──────────────────────────────────────────────────────────────────────
    public IEnumerable<BackupFileInfo> GetBackupFiles()
    {
        return Directory.GetFiles(_backupDir, "*.sql")
            .Select(f => new FileInfo(f))
            .OrderByDescending(f => f.LastWriteTime)
            .Select(f => new BackupFileInfo
            {
                FileName    = f.Name,
                SizeKb      = (int)(f.Length / 1024),
                CreatedAt   = f.LastWriteTime
            });
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Удалить файл резервной копии
    // ──────────────────────────────────────────────────────────────────────
    public bool DeleteBackup(string fileName)
    {
        var file = Path.Combine(_backupDir, Path.GetFileName(fileName));
        if (!System.IO.File.Exists(file)) return false;
        System.IO.File.Delete(file);
        return true;
    }

    // ──────────────────────────────────────────────────────────────────────
    //  Helpers
    // ──────────────────────────────────────────────────────────────────────
    private static string? FindPgDump() => FindTool("pg_dump");
    private static string? FindPsql()   => FindTool("psql");

    private static string? FindTool(string name)
    {
        // 1. Проверяем PATH
        var inPath = OperatingSystem.IsWindows()
            ? FindInPath(name + ".exe")
            : FindInPath(name);
        if (inPath != null) return inPath;

        // 2. Типичные пути Windows
        if (OperatingSystem.IsWindows())
        {
            var pgBase = @"C:\Program Files\PostgreSQL";
            if (Directory.Exists(pgBase))
            {
                var latest = Directory.GetDirectories(pgBase)
                    .OrderByDescending(d => d).FirstOrDefault();
                if (latest != null)
                {
                    var path = Path.Combine(latest, "bin", name + ".exe");
                    if (File.Exists(path)) return path;
                }
            }
        }
        return null;
    }

    private static string? FindInPath(string exe)
    {
        var pathEnv = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in pathEnv.Split(Path.PathSeparator))
        {
            var full = Path.Combine(dir.Trim(), exe);
            if (File.Exists(full)) return full;
        }
        return null;
    }

    private static PgConnInfo ParseConnectionString(string cs)
    {
        var info = new PgConnInfo();
        foreach (var part in cs.Split(';'))
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2) continue;
            switch (kv[0].Trim().ToLower())
            {
                case "host":     info.Host     = kv[1].Trim(); break;
                case "port":     info.Port     = kv[1].Trim(); break;
                case "database": info.Database = kv[1].Trim(); break;
                case "username": info.User     = kv[1].Trim(); break;
                case "password": info.Password = kv[1].Trim(); break;
            }
        }
        return info;
    }

    private record PgConnInfo
    {
        public string Host     { get; set; } = "localhost";
        public string Port     { get; set; } = "5432";
        public string Database { get; set; } = "clinic";
        public string User     { get; set; } = "postgres";
        public string Password { get; set; } = "";
    }
}

public record BackupFileInfo
{
    public string   FileName  { get; init; } = "";
    public int      SizeKb    { get; init; }
    public DateTime CreatedAt { get; init; }
}
