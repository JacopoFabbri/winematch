namespace WineMatch.Api.Models.Events;

public sealed record EventCommentDto(Guid Id, Guid EventId, string AuthorId, string Text, DateTimeOffset CreatedAt);
