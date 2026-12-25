using System.Collections.Concurrent;

namespace JobMagnet.Matching.Scoring;

// Counts requests that came back without a score for a job. Kept in memory on purpose:
// a restart allows a few more tries, which also gives a new model or prompt a chance.
public class ScoringAttempts
{
    private readonly ConcurrentDictionary<(Guid UserId, Guid JobId), int> _failures = new();

    public void RecordFailure(Guid userId, Guid jobId) =>
        _failures.AddOrUpdate((userId, jobId), 1, (_, count) => count + 1);

    public void Clear(Guid userId, Guid jobId) => _failures.TryRemove((userId, jobId), out _);

    public bool CanTry(Guid userId, Guid jobId, int maxAttempts) =>
        _failures.GetValueOrDefault((userId, jobId)) < maxAttempts;
}
