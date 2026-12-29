namespace WineMatch.Events.Models;

public sealed record GuestList(IReadOnlyList<GuestView> Items);
