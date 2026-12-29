using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Repositories.INT;

public interface ICandidateRepository
{
    Task<Candidate?> GetAsync(string userId, CancellationToken ct);

    Task<List<Candidate>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct);

    Task<bool> ExistsAsync(string userId, CancellationToken ct);

    /// <summary>Inserts or replaces the row, unless the stored one reflects a newer change of Profiles.</summary>
    Task SaveAsync(Candidate candidate, CancellationToken ct);

    Task<int> DeleteAsync(string userId, CancellationToken ct);

    /// <summary>
    /// Who can appear in the pool of the viewer: at least <see cref="Candidate.MinDrinksToAppear"/> drinks, inside
    /// the filters, not the viewer, never seen by them. The most recently changed first, up to the limit.
    /// </summary>
    Task<List<Candidate>> FindAsync(CandidateFilter filter, CancellationToken ct);
}
