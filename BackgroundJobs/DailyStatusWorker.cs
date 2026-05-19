using PennyMonster.Services;

namespace PennyMonster.Workers;

public class DailyStatusWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DailyStatusWorker> _logger;

    public DailyStatusWorker(IServiceScopeFactory scopeFactory, ILogger<DailyStatusWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("PennyMonster Daily Status Worker has started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                _logger.LogInformation("Wake up: Running daily financial status checks...");

                using (var scope = _scopeFactory.CreateScope())
                {
                    var tabService = scope.ServiceProvider.GetRequiredService<ITabService>();

                    await tabService.ProcessOverdueTabsAsync();

                    _logger.LogInformation("Daily financial checks completed successfully.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while the background worker was processing tabs.");
            }

            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}