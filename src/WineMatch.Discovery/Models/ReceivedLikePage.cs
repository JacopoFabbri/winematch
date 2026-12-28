namespace WineMatch.Discovery.Models;

/// <summary>Newest first.</summary>
public sealed record ReceivedLikePage(IReadOnlyList<ReceivedLike> Items, int Page, int PageSize, int Total);
