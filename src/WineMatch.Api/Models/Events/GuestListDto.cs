namespace WineMatch.Api.Models.Events;

public sealed record GuestListDto(IReadOnlyList<GuestDto> Items);
