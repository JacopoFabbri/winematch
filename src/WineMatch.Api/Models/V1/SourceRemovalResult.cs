namespace WineMatch.Api.Models.V1;

/// <summary>
/// <paramref name="Kept"/>: drinks still in a card or a post, without the photo of the source.
/// <paramref name="Complete"/> false: some photos are left, the same request goes on from there.
/// </summary>
public sealed record SourceRemovalResult(string Source, int Photos, int Deleted, int Kept, bool Complete);
