using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

public interface IPoolQuerySubService
{
    /// <summary>The candidates inside the filters and never seen, the most recently changed first (bounded).</summary>
    Task<List<Candidate>> FindAsync(PoolSettings settings, DateOnly today, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> (too many ids).</summary>
    Task MarkSeenAsync(string viewerId, MarkSeenRequest request, DateTimeOffset now, CancellationToken ct);
}
