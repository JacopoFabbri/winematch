namespace WineMatch.Events.Models;

/// <summary>The photos of the deleted event: the gateway deletes their files.</summary>
public sealed record DeletedEvent(IReadOnlyList<Guid> PhotoIds);
