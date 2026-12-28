using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Discovery.Models;

/// <summary>What the taste vector reads of a catalog drink (the Catalog answers more fields, ignored here).</summary>
public sealed record DrinkAttributes(Guid Id, DrinkCategory Category, string? Style, string? Country, string? Region);
