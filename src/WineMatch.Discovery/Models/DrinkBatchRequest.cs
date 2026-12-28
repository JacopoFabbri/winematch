namespace WineMatch.Discovery.Models;

/// <summary>Body of <c>internal/drinks/batch</c> of the Catalog.</summary>
public sealed record DrinkBatchRequest(IReadOnlyList<Guid> Ids)
{
    public const int MaxIds = 100;
}
