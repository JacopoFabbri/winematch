namespace WineMatch.Discovery.Models;

/// <summary>A candidate with the cosine of its vector and the viewer's.</summary>
public sealed record ScoredCandidate(string UserId, double Similarity)
{
    public static ScoredCandidate Create(string userId, double similarity)
    {
        return new ScoredCandidate(userId, similarity);
    }

    public int Affinity
    {
        get
        {
            return (int)Math.Floor((Similarity * 100) + 0.5);
        }
    }

    public PoolPick ToPick(PoolKind kind)
    {
        return new PoolPick(UserId, Affinity, kind);
    }

    public UserAffinity ToAffinity()
    {
        return new UserAffinity(UserId, Affinity);
    }
}
