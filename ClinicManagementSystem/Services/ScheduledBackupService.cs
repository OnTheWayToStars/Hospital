namespace ClinicManagementSystem.Services;

/// <summary>
/// Плановое резервное копирование. Интервал задаётся в appsettings.json → Backup:IntervalHours (по умолчанию 24 ч).
/// </summary>
public class ScheduledBackupService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<ScheduledBackupService> _logger;
    private readonly TimeSpan _interval;

    public ScheduledBackupService(IServiceProvider services,
                                   IConfiguration cfg,
                                   ILogger<ScheduledBackupService> logger)
    {
        _services = services;
        _logger   = logger;
        var hours = cfg.GetValue<int>("Backup:IntervalHours");
        _interval = TimeSpan.FromHours(hours > 0 ? hours : 24);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Плановое резервное копирование запущено. Интервал: {Interval}", _interval);

        await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken); // первый запуск через минуту после старта

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = _services.CreateScope();
                var svc = scope.ServiceProvider.GetRequiredService<BackupService>();
                var (success, fileName, message) = await svc.CreateBackupAsync();

                if (success)
                    _logger.LogInformation("[AutoBackup] OK → {File}", fileName);
                else
                    _logger.LogWarning("[AutoBackup] FAILED → {Msg}", message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "[AutoBackup] Необработанная ошибка");
            }

            await Task.Delay(_interval, stoppingToken);
        }
    }
}
