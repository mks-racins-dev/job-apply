using System.Text.Json;
using System.Text.RegularExpressions;
using JobMagnet.Data;
using JobMagnet.Data.Entities;
using JobMagnet.Matching;
using JobMagnet.Matching.Profiles;
using JobMagnet.Matching.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobMagnet.Tests.Matching;

public sealed partial class MatchingServiceTests : IDisposable
{
    private const int MaxAttempts = 3;

    private readonly JobMagnetDbContext _db = new(
        new DbContextOptionsBuilder<JobMagnetDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private readonly ScoringAttempts _attempts = new();

    [Fact]
    public async Task Run_SecondBatchFails_KeepsFirstBatchAndRetriesOnlyTheRest()
    {
        await SeedAsync(jobCount: 2);
        var claude = new FakeClaudeJsonClient(ScoreAll, _ => throw new HttpRequestException("down"), ScoreAll);

        await RunAsync(claude);
        Assert.Equal(1, await _db.Matches.CountAsync());

        await RunAsync(claude);
        Assert.Equal(2, await _db.Matches.CountAsync());
        Assert.Equal(3, claude.Calls);
    }

    [Fact]
    public async Task Run_FirstBatchFails_StillScoresTheSecond()
    {
        await SeedAsync(jobCount: 2);

        await RunAsync(new FakeClaudeJsonClient(_ => throw new TaskCanceledException("timeout"), ScoreAll));

        Assert.Equal(1, await _db.Matches.CountAsync());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("""{"results": []}""")]
    [InlineData("""{"results": [""")]
    public async Task Run_NoUsableScore_StopsAskingAfterMaxAttempts(string? answer)
    {
        await SeedAsync(jobCount: 1);
        var claude = new FakeClaudeJsonClient(_ => answer);

        for (var run = 0; run < MaxAttempts + 2; run++)
        {
            await RunAsync(claude);
        }

        Assert.Equal(MaxAttempts, claude.Calls);
    }

    [Fact]
    public async Task Run_Outage_DoesNotUseUpAttempts()
    {
        await SeedAsync(jobCount: 1);
        var down = new FakeClaudeJsonClient(_ => throw new HttpRequestException("down"));
        for (var run = 0; run < MaxAttempts + 2; run++)
        {
            await RunAsync(down);
        }

        await RunAsync(new FakeClaudeJsonClient(ScoreAll));

        Assert.Equal(1, await _db.Matches.CountAsync());
    }

    [Fact]
    public async Task Run_Cancelled_Throws()
    {
        await SeedAsync(jobCount: 1);
        using var cts = new CancellationTokenSource();
        var claude = new FakeClaudeJsonClient(_ =>
        {
            cts.Cancel();
            throw new OperationCanceledException(cts.Token);
        });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunAsync(claude, cts.Token));
    }

    public void Dispose() => _db.Dispose();

    private Task<int> RunAsync(FakeClaudeJsonClient claude, CancellationToken cancellationToken = default)
    {
        var options = Options.Create(new MatchingOptions { JobsPerScoringRequest = 1, MaxScoringAttempts = MaxAttempts });
        var service = new MatchingService(
            _db, new JobScorer(claude), _attempts, options, TimeProvider.System, NullLogger<MatchingService>.Instance);
        return service.RunForAllUsersAsync(cancellationToken);
    }

    private async Task SeedAsync(int jobCount)
    {
        var profile = new CandidateProfile { FirstName = "Anna", HardSkills = ["Docker"], WorkModes = ["remote"] };
        _db.Profiles.Add(new Profile { UserId = Guid.NewGuid(), Data = profile.ToJson(), IsConfirmed = true });
        _db.Jobs.AddRange(Enumerable.Range(0, jobCount).Select(i => new Job
        {
            Source = "test",
            ExternalId = $"{i}",
            Url = "https://example.com",
            Title = "Docker engineer",
            DedupeHash = $"{i}"
        }));
        await _db.SaveChangesAsync();
    }

    private static string ScoreAll(string prompt) => JsonSerializer.Serialize(new
    {
        results = JobId().Matches(prompt).Select(m => new
        {
            jobId = m.Groups[1].Value,
            score = 80,
            reason = "Fits.",
            matchedSkills = Array.Empty<string>(),
            missingSkills = Array.Empty<string>()
        })
    });

    [GeneratedRegex("<job id=\"([^\"]+)\">")]
    private static partial Regex JobId();
}
