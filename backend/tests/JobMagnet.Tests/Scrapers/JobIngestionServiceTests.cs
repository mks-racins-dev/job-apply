using JobMagnet.Data;
using JobMagnet.Scrapers;
using JobMagnet.Scrapers.Ingestion;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobMagnet.Tests.Scrapers;

public sealed class JobIngestionServiceTests : IDisposable
{
    private readonly JobMagnetDbContext _db = new(
        new DbContextOptionsBuilder<JobMagnetDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly JobIngestionService _service;

    public JobIngestionServiceTests() => _service = new JobIngestionService(
        _db, [], Options.Create(new ScraperOptions()), TimeProvider.System, NullLogger<JobIngestionService>.Instance);

    [Fact]
    public async Task IngestSource_TimeoutOrParserError_IsSkippedAndNextSourceIsSaved()
    {
        var timeout = new FakeJobSource(() => throw new TaskCanceledException("timeout"));
        var changedLayout = new FakeJobSource(() => throw new FormatException("layout"));
        var healthy = new FakeJobSource(() =>
            [new ScrapedJob("test", "1", "https://example.com", "Cook", null, null, null, null, string.Empty, null)]);

        Assert.Equal(0, await _service.IngestSourceAsync(timeout, CancellationToken.None));
        Assert.Equal(0, await _service.IngestSourceAsync(changedLayout, CancellationToken.None));
        Assert.Equal(1, await _service.IngestSourceAsync(healthy, CancellationToken.None));
        Assert.Equal(1, await _db.Jobs.CountAsync());
    }

    [Fact]
    public async Task IngestSource_Cancelled_Throws()
    {
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();
        var source = new FakeJobSource(() => throw new OperationCanceledException(cts.Token));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => _service.IngestSourceAsync(source, cts.Token));
    }

    public void Dispose() => _db.Dispose();
}
