namespace WineMatch.Api.Models.Events;

/// <summary>What Events deleted for a user; the gateway deletes the files of <see cref="Photos"/>.</summary>
public sealed record EventsUserDataDto(IReadOnlyList<DeletedEventPhotoDto> Photos);
