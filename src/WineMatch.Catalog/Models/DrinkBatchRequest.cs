namespace WineMatch.Catalog.Models;

/// <summary>Drinks to read in one call (the entries of a taste card page), whatever their status.</summary>
public sealed record DrinkBatchRequest(IReadOnlyList<Guid> Ids)
{
    public const int MaxIds = 100;
}
