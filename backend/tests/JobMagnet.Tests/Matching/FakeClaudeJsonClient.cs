using System.Text.Json;

using JobMagnet.Matching;

namespace JobMagnet.Tests.Matching;

// Answers each request with the next step; the last step repeats.
public class FakeClaudeJsonClient(params Func<string, string?>[] steps) : IClaudeJsonClient
{
    public int Calls { get; private set; }

    public Task<string?> CompleteJsonAsync(
        string systemPrompt, string userPrompt, IReadOnlyDictionary<string, JsonElement> schema, CancellationToken cancellationToken)
    {
        var step = steps[Math.Min(Calls, steps.Length - 1)];
        Calls++;
        return Task.FromResult(step(userPrompt));
    }
}
