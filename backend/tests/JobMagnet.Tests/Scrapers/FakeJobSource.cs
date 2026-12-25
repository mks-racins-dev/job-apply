using JobMagnet.Scrapers;

namespace JobMagnet.Tests.Scrapers;

public class FakeJobSource(Func<IReadOnlyList<ScrapedJob>> fetch) : IJobSource
{
    public string Name => "test";

    public Task<IReadOnlyList<ScrapedJob>> FetchAsync(CancellationToken cancellationToken) => Task.FromResult(fetch());
}
