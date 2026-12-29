namespace WineMatch.Api.Models.Events;

/// <summary>Filters of the Events section, passed through to Events; <see cref="To"/> is the last day included.</summary>
public sealed record EventSearchQuery(string? CountryCode, string? CityOsmId, DateOnly? From, DateOnly? To, DateTimeOffset? AfterAt, Guid? AfterId, int? Limit);
