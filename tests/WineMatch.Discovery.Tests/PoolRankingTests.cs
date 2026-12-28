using WineMatch.Discovery.Models;
using WineMatch.Discovery.SubServices.IMPL;

namespace WineMatch.Discovery.Tests;

public sealed class PoolRankingTests
{
    private static readonly TasteVector Viewer = new(["a", "b"], [1.0, 1.0]);

    private readonly PoolRankingSubService _ranking = new();

    [Fact]
    public void Mix_70_30_SimilarFromTheTopDifferentSpread()
    {
        var candidates = Candidates(20);

        var page = _ranking.Rank(Viewer, candidates, 70, 10, seed: 42);

        Assert.Equal(10, page.Count);
        Assert.Equal(7, page.Count(p => p.Kind == PoolKind.Similar));
        Assert.Equal(3, page.Count(p => p.Kind == PoolKind.Different));
        Assert.Equal(["near-00", "near-01", "near-02", "near-03", "near-04", "near-05", "near-06"], page.Where(p => p.Kind == PoolKind.Similar).Select(p => p.UserId));
        Assert.All(page.Where(p => p.Kind == PoolKind.Different), p => Assert.StartsWith("far-", p.UserId, StringComparison.Ordinal));
        Assert.NotEqual(PoolKind.Different, page[0].Kind);
        Assert.NotEqual(PoolKind.Different, page[1].Kind);
    }

    [Fact]
    public void SameSeed_SamePage_OtherSeed_OtherDifferentCards()
    {
        var candidates = Candidates(40);

        var a = _ranking.Rank(Viewer, candidates, 50, 10, seed: 1);
        var b = _ranking.Rank(Viewer, candidates, 50, 10, seed: 1);
        var c = _ranking.Rank(Viewer, candidates, 50, 10, seed: 2);

        Assert.Equal(a, b);
        Assert.NotEqual(a.Where(p => p.Kind == PoolKind.Different), c.Where(p => p.Kind == PoolKind.Different));
    }

    [Fact]
    public void OneHalfShort_TheOtherFillsThePage()
    {
        var page = _ranking.Rank(Viewer, Candidates(4), 100, 4, seed: 7);

        Assert.Equal(4, page.Count);
        Assert.Equal(2, page.Count(p => p.Kind == PoolKind.Different));
    }

    [Fact]
    public void FewerCandidatesThanTheLimit_ReturnsThemAll_NoneReturnsEmpty()
    {
        Assert.Equal(3, _ranking.Rank(Viewer, Candidates(3), 70, 10, seed: 3).Count);
        Assert.Empty(_ranking.Rank(Viewer, [], 70, 10, seed: 3));
    }

    [Fact]
    public void Affinity_IsTheCosineInPercent()
    {
        var page = _ranking.Rank(Viewer, [Builders.Candidate("same", "a", "b"), Builders.Candidate("half", "a", "z")], 100, 2, seed: 0);

        Assert.Equal(100, page.Single(p => p.UserId == "same").Affinity);
        Assert.Equal(50, page.Single(p => p.UserId == "half").Affinity);
    }

    [Fact]
    public void Seed_ChangesWithTheDay_NotWithinIt()
    {
        var day = new DateOnly(2026, 12, 28);

        Assert.Equal(_ranking.SeedFor("u", day), _ranking.SeedFor("u", day));
        Assert.NotEqual(_ranking.SeedFor("u", day), _ranking.SeedFor("u", day.AddDays(1)));
    }

    /// <summary>Half close to the viewer (sharing "a" and "b"), half far (sharing nothing).</summary>
    private static List<Candidate> Candidates(int count)
    {
        List<Candidate> candidates = [];
        for (var i = 0; i < count / 2; i++)
        {
            candidates.Add(Builders.Candidate($"near-{i:00}", "a", "b", $"x{i:00}"));
            candidates.Add(Builders.Candidate($"far-{i:00}", $"y{i:00}"));
        }

        if (count % 2 == 1)
        {
            candidates.Add(Builders.Candidate("near-odd", "a"));
        }

        return candidates;
    }
}
