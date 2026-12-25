using JobMagnet.Scrapers;
using JobMagnet.Scrapers.Ingestion;
using Microsoft.Extensions.Options;

namespace JobMagnet.Worker;

public partial class PipelineBackgroundService(
    IServiceScopeFactory scopeFactory,
    IOptions<ScraperOptions> options,
    ILogger<PipelineBackgroundService> logger) : BackgroundService
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Ingestion finished: {Added} new jobs")]
    private static partial void LogIngestionFinished(ILogger logger, int added);

    [LoggerMessage(Level = LogLevel.Error, Message = "Ingestion run failed, trying again on the next run")]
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
        var ingestion = scope.ServiceProvider.GetRequiredService<JobIngestionService>();
        var added = await ingestion.RunAsync(stoppingToken);
        LogIngestionFinished(logger, added);
    }
}
