namespace WineMatch.Api.Models.Social;

public sealed record CommentDto(Guid Id, Guid PostId, string AuthorId, string Text, DateTimeOffset CreatedAt);
