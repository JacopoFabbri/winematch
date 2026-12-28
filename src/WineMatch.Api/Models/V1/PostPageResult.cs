namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Next"/> is null on the last page.</summary>
public sealed record PostPageResult(IReadOnlyList<PostResult> Items, PostCursorResult? Next);
