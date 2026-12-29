namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Next"/> null: no more events for these filters.</summary>
public sealed record EventPageResult(IReadOnlyList<EventResult> Items, EventCursorResult? Next);
