using SiteAvailableScanner.Application;

namespace SiteAvailableScaner;

public class MonitorCheckWorker(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<MonitorCheckWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(configuration.GetValue("Monitoring:PollIntervalSeconds", 10));
        using var timer = new PeriodicTimer(interval);

        do // сделай сразу, а не жди, while (await timer.WaitForNextTickAsync(stoppingToken));
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var checkService = scope.ServiceProvider.GetRequiredService<IMonitorCheckService>();
                await checkService.CheckDueMonitorsAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Scheduled monitor check failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}
