namespace WineMatch.Social.Models;

/// <summary><see cref="Next"/> is null on the last page.</summary>
public sealed record PostPage(IReadOnlyList<PostView> Items, PostCursor? Next);
