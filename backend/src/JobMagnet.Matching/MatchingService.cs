using System.Text.Json;

using JobMagnet.Data;
using JobMagnet.Data.Entities;
using JobMagnet.Matching.Profiles;
using JobMagnet.Matching.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobMagnet.Matching;

public partial class MatchingService(
    JobMagnetDbContext db,
    JobScorer scorer,
    ScoringAttempts attempts,
    IOptions<MatchingOptions> options,
    TimeProvider timeProvider,
    ILogger<MatchingService> logger)
{
    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId}: profile could not be read, skipping")]
    private static partial void LogProfileUnreadable(ILogger logger, Guid userId);

    [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId}: scored {Scored} of {Candidates} candidates, {Strong} above threshold")]
    private static partial void LogScored(ILogger logger, Guid userId, int scored, int candidates, int strong);

    [LoggerMessage(Level = LogLevel.Error, Message = "User {UserId}: scoring a batch of {Count} jobs failed")]
    private static partial void LogBatchFailed(ILogger logger, Exception exception, Guid userId, int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId}: {Count} jobs came back without a score")]
    private static partial void LogUnscored(ILogger logger, Guid userId, int count);

    public async Task<int> RunForAllUsersAsync(CancellationToken cancellationToken)
    {
        var profiles = await db.Profiles.AsNoTracking()
            .Where(p => p.IsConfirmed)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var total = 0;
        foreach (var profile in profiles)
        {
            total += await RunForProfileAsync(profile, cancellationToken).ConfigureAwait(false);
        }

        return total;
    }

    public async Task<int> RunForProfileAsync(Profile profile, CancellationToken cancellationToken)
    {
        var settings = options.Value;
        if (CandidateProfile.FromJson(profile.Data) is not { } candidate)
        {
            LogProfileUnreadable(logger, profile.UserId);
            return 0;
        }

        var alreadyMatched = db.Matches.Where(m => m.UserId == profile.UserId).Select(m => m.JobId);
        var unmatchedJobs = await db.Jobs.AsNoTracking()
            .Where(j => j.IsActive && j.SubmittedByUserId == null && !alreadyMatched.Contains(j.Id))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var candidates = CandidatePrefilter.SelectCandidates(
            ProfileTerms.FromProfile(candidate),
            unmatchedJobs.Where(j => attempts.CanTry(profile.UserId, j.Id, settings.MaxScoringAttempts)),
            settings.MaxCandidatesPerUser);

        var scored = 0;
        var strongMatches = 0;
        foreach (var batch in candidates.Chunk(settings.JobsPerScoringRequest))
        {
            var scores = await ScoreBatchAsync(profile.UserId, candidate, batch, cancellationToken).ConfigureAwait(false);
            db.Matches.AddRange(scores.Select(score => ToMatch(profile.UserId, score)));

            // Save per batch: these scores are already paid for, so a later failure must not lose them.
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
            scored += scores.Count;
            strongMatches += scores.Count(score => score.Score >= settings.NotifyThreshold);
        }

        LogScored(logger, profile.UserId, scored, candidates.Count, strongMatches);
        return strongMatches;
    }

    private async Task<IReadOnlyList<JobScore>> ScoreBatchAsync(
        Guid userId, CandidateProfile candidate, Job[] batch, CancellationToken cancellationToken)
    {
        IReadOnlyList<JobScore> scores;
        try
        {
            scores = await scorer.ScoreAsync(candidate, batch, cancellationToken).ConfigureAwait(false);
        }
        catch (JsonException ex)
        {
            // Claude answered, but unreadably (e.g. cut off by the token limit): that counts as a paid try.
            LogBatchFailed(logger, ex, userId, batch.Length);
            scores = [];
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
        {
            // An outage, rate limit or timeout says nothing about the jobs, so it doesn't use up their tries.
            LogBatchFailed(logger, ex, userId, batch.Length);
            return [];
        }

        RecordAttempts(userId, batch, scores);
        return scores;
    }

    private void RecordAttempts(Guid userId, Job[] batch, IReadOnlyList<JobScore> scores)
    {
        var scoredIds = scores.Select(s => s.JobId).ToHashSet();
        foreach (var jobId in scoredIds)
        {
            attempts.Clear(userId, jobId);
        }

        var unscored = batch.Where(j => !scoredIds.Contains(j.Id)).ToList();
        foreach (var job in unscored)
        {
            attempts.RecordFailure(userId, job.Id);
        }

        if (unscored.Count > 0)
        {
            LogUnscored(logger, userId, unscored.Count);
        }
    }

    // Low scores are stored too, so the same job isn't sent to Claude again on the next run.
    private Match ToMatch(Guid userId, JobScore score) => new()
    {
        UserId = userId,
        JobId = score.JobId,
        Score = score.Score,
        Reason = score.Reason,
        MatchedSkills = score.MatchedSkills,
        MissingSkills = score.MissingSkills,
        CreatedAt = timeProvider.GetUtcNow()
    };
}
