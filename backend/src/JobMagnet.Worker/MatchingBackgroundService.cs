using JobMagnet.Matching;
using Microsoft.Extensions.Options;

namespace JobMagnet.Worker;

// Runs on its own short interval so a freshly confirmed profile gets matches within minutes,
// not after the next scrape. Repeat runs are cheap: already-scored jobs never go back to Claude.
public partial class MatchingBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<MatchingOptions> options,
    ILogger<MatchingBackgroundService> logger) : BackgroundService
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Matching finished: {StrongMatches} strong matches")]
    private static partial void LogMatchingFinished(ILogger logger, int strongMatches);

    [LoggerMessage(Level = LogLevel.Error, Message = "Matching run failed, trying again on the next run")]
    private static partial void LogRunFailed(ILogger logger, Exception exception);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(options.Value.RunInterval);

        do
        {
            try
            {
                await RunOnceAsync(stoppingToken);
            }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                // An unhandled exception here would stop the whole worker, including the other service.
                LogRunFailed(logger, ex);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task RunOnceAsync(CancellationToken stoppingToken)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var matching = scope.ServiceProvider.GetRequiredService<MatchingService>();
        var strongMatches = await matching.RunForAllUsersAsync(stoppingToken);
        if (strongMatches > 0)
        {
            LogMatchingFinished(logger, strongMatches);
        }
    }
}
