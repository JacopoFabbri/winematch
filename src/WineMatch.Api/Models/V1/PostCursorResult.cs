namespace WineMatch.Api.Models.V1;

/// <summary>Sent back as <c>beforeAt</c> and <c>beforeId</c> to read the next page.</summary>
public sealed record PostCursorResult(DateTimeOffset At, Guid Id);
