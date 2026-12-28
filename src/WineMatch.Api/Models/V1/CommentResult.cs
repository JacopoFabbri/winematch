namespace WineMatch.Api.Models.V1;

/// <summary><see cref="CanDelete"/>: the viewer wrote the comment or the post.</summary>
public sealed record CommentResult(Guid Id, PostUserResult Author, string Text, DateTimeOffset CreatedAt, bool CanDelete);
