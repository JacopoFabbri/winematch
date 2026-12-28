using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Profiles;

public sealed record TasteEntryDto(Guid DrinkId, DrinkCategory Category, int Position, int Score, string? Note, IReadOnlyList<VintageDto> Vintages);
