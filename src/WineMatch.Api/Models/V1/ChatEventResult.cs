namespace WineMatch.Api.Models.V1;

/// <summary>An event sent in the chat (from the pool): the client loads it from <c>/api/v1/events/{id}</c>.</summary>
public sealed record ChatEventResult(Guid EventId, string SenderUserId, DateTimeOffset SentAt);
