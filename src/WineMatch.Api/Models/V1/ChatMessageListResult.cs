namespace WineMatch.Api.Models.V1;

public sealed record ChatMessageListResult(IReadOnlyList<ChatMessageResult> Items, bool HasMore);
