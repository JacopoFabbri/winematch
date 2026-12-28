using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Status"/>: "Approved", "Pending" or "Rejected".</summary>
public sealed record DrinkResult(Guid Id, DrinkCategory Category, string Name, string? Producer, string? Style, string? Country, string? Region, decimal? Abv, string Status);
