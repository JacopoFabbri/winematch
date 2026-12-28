namespace WineMatch.Api.Models.V1;

/// <summary>Newest first.</summary>
public sealed record ReceivedLikePageResult(IReadOnlyList<ReceivedLikeResult> Items, int Page, int PageSize, int Total);
