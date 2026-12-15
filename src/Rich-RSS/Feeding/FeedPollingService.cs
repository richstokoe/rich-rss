using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Rich_RSS.Feeding;

/// <summary>
/// Background service that periodically refreshes all feeds for the default tenant.
/// </summary>
public class FeedPollingService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly PollingOptions _options;
    private readonly ILogger<FeedPollingService> _logger;

    public FeedPollingService(
        IServiceScopeFactory scopeFactory,
        IOptions<PollingOptions> options,
        ILogger<FeedPollingService> logger)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
        {
            _logger.LogInformation("Feed polling is disabled.");
            return;
        }

        _logger.LogInformation(
            "Feed polling started. Interval: {Interval}, Initial delay: {InitialDelay}",
            _options.Interval,
            _options.InitialDelay);

        // Wait for the initial delay before starting the first poll cycle.
        await Task.Delay(_options.InitialDelay, stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PollAllFeedsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown.
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during feed polling cycle.");
            }

            await Task.Delay(_options.Interval, stoppingToken);
        }

        _logger.LogInformation("Feed polling stopped.");
    }

    private async Task PollAllFeedsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var ingestionService = scope.ServiceProvider.GetRequiredService<FeedIngestionService>();

        // For now, poll the default tenant. Multi-tenant polling can be added later.
        var outcomes = await ingestionService.RefreshAllAsync(FeedRegistration.DefaultTenantId, cancellationToken);

        var successful = 0;
        var failed = 0;
        foreach (var outcome in outcomes)
        {
            if (outcome.IsSuccess)
                successful++;
            else
                failed++;
        }

        _logger.LogInformation(
            "Polling cycle completed. {Successful} feeds succeeded, {Failed} feeds failed.",
            successful,
            failed);
    }
}