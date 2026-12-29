namespace WineMatch.Events.Models;

/// <summary><see cref="Answer"/>: "Going", "Maybe" or "NotGoing".</summary>
public sealed record AnswerRequest(string? Answer);
