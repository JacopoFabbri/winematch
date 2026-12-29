using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

/// <summary>Orders one page of the pool from the candidates that passed the filters.</summary>
public interface IPoolRankingSubService
{
    /// <summary>
    /// <paramref name="similarPercent"/>% of the page are the closest candidates in order of similarity; the rest
    /// are drawn (with <paramref name="seed"/>) from the farther half, and spread evenly among the similar ones.
    /// When one half runs out the other fills the page. Same input and seed, same page.
    /// </summary>
    IReadOnlyList<PoolPick> Rank(TasteVector viewer, IReadOnlyList<Candidate> candidates, int similarPercent, int limit, int seed);

    /// <summary>The seed of a viewer for a day: the different cards change from one day to the next, not between two requests.</summary>
    int SeedFor(string viewerId, DateOnly today);

    /// <summary>The affinity of each candidate with the viewer, in the order of <paramref name="candidates"/>.</summary>
    IReadOnlyList<UserAffinity> Affinities(TasteVector viewer, IReadOnlyList<Candidate> candidates);
}
