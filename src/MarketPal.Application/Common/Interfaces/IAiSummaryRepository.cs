using MarketPal.Domain.Ai;

namespace MarketPal.Application.Common.Interfaces;

public interface IAiSummaryRepository : IRepository<AiSummary>
{
    Task<AiSummary?> FindAsync(string summaryType, string targetKey, CancellationToken ct = default);

    Task<bool> IsUnlockedAsync(Guid userId, Guid aiSummaryId, CancellationToken ct = default);

    /// <summary>Target keys (of the given type) that already have a generated summary — for list flags.</summary>
    Task<HashSet<string>> GetExistingTargetKeysAsync(
        string summaryType, IEnumerable<string> targetKeys, CancellationToken ct = default);

    /// <summary>Target keys (of the given type) the user has unlocked — for list flags.</summary>
    Task<HashSet<string>> GetUnlockedTargetKeysAsync(
        Guid userId, string summaryType, IEnumerable<string> targetKeys, CancellationToken ct = default);

    void AddSummary(AiSummary summary);
    void AddUnlock(AiSummaryUnlock unlock);

    /// <summary>Persists the Czech translation of a summary's content (lazy fill on first Czech view).</summary>
    Task SetContentCsAsync(Guid aiSummaryId, string contentCs, CancellationToken ct = default);
}
