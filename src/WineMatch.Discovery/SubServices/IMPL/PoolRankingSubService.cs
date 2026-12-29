using System.Globalization;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class PoolRankingSubService : IPoolRankingSubService
{
    private const uint FnvOffset = 2166136261;
    private const uint FnvPrime = 16777619;
    private const double Percent = 100.0;

    public IReadOnlyList<PoolPick> Rank(TasteVector viewer, IReadOnlyList<Candidate> candidates, int similarPercent, int limit, int seed)
    {
        List<ScoredCandidate> scored = [];
        foreach (var candidate in candidates)
        {
            scored.Add(ScoredCandidate.Create(candidate.UserId, viewer.CosineWith(candidate.Vector)));
        }

        var ordered = scored.OrderByDescending(SimilarityOf).ThenBy(UserIdOf, StringComparer.Ordinal).ToList();
        var size = Math.Min(Math.Max(0, limit), ordered.Count);
        var split = (ordered.Count + 1) / 2;
        var near = ordered.GetRange(0, split);
        var far = Shuffle(ordered.GetRange(split, ordered.Count - split), seed);

        var wantedSimilar = (int)Math.Floor((size * Math.Clamp(similarPercent, 0, 100) / Percent) + 0.5);
        var similar = Math.Min(wantedSimilar, near.Count);
        var different = Math.Min(size - wantedSimilar, far.Count);
        var missing = size - similar - different;
        var extraSimilar = Math.Min(missing, near.Count - similar);
        similar += extraSimilar;
        different += missing - extraSimilar;

        return Interleave(near.GetRange(0, similar), far.GetRange(0, different));
    }

    public int SeedFor(string viewerId, DateOnly today)
    {
        var text = viewerId + "|" + today.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var hash = FnvOffset;
        foreach (var c in text)
        {
            hash = unchecked((hash ^ c) * FnvPrime);
        }

        return unchecked((int)hash);
    }

    public IReadOnlyList<UserAffinity> Affinities(TasteVector viewer, IReadOnlyList<Candidate> candidates)
    {
        List<UserAffinity> affinities = [];
        foreach (var candidate in candidates)
        {
            affinities.Add(ScoredCandidate.Create(candidate.UserId, viewer.CosineWith(candidate.Vector)).ToAffinity());
        }

        return affinities;
    }

    /// <summary>Different cards at the positions where floor(i·d/n) steps up: evenly spread, never all at the end.</summary>
    private static List<PoolPick> Interleave(List<ScoredCandidate> similar, List<ScoredCandidate> different)
    {
        var total = similar.Count + different.Count;
        List<PoolPick> page = [];
        int s = 0, d = 0;
        for (var i = 0; i < total; i++)
        {
            var differentHere = (long)(i + 1) * different.Count / total > (long)i * different.Count / total;
            if (differentHere && d < different.Count)
            {
                page.Add(different[d++].ToPick(PoolKind.Different));
            }
            else
            {
                page.Add(similar[s++].ToPick(PoolKind.Similar));
            }
        }

        return page;
    }

    private static List<ScoredCandidate> Shuffle(List<ScoredCandidate> items, int seed)
    {
        // Seeded System.Random: the same sequence for the same seed on every run.
        var random = new Random(seed);
        for (var i = items.Count - 1; i > 0; i--)
        {
            var j = random.Next(i + 1);
            (items[i], items[j]) = (items[j], items[i]);
        }

        return items;
    }

    private static double SimilarityOf(ScoredCandidate candidate)
    {
        return candidate.Similarity;
    }

    private static string UserIdOf(ScoredCandidate candidate)
    {
        return candidate.UserId;
    }
}
