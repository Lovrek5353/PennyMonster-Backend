using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using PennyMonster.Services; // Ensure this matches your namespace for ITabService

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

                // 1. Create the scope to access Scoped Services (ITabService)
                using (var scope = _scopeFactory.CreateScope())
                {
                    // 2. Resolve the service from the scope
                    var tabService = scope.ServiceProvider.GetRequiredService<ITabService>();

                    // 3. Execute the automated task
                    await tabService.ProcessOverdueTabsAsync();

                    _logger.LogInformation("Daily financial checks completed successfully.");
                }
            }
            catch (Exception ex)
            {
                // Ensures a single failure doesn't kill the background thread for the life of the API
                _logger.LogError(ex, "An error occurred while the background worker was processing tabs.");
            }

            // 4. Wait 24 hours before checking again
            // TIP: Change this to TimeSpan.FromSeconds(30) for your local testing!
            await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
        }
    }
}