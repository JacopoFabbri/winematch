using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Models.Profiles;

public sealed record RankedDrinkDto(string UserId, Guid DrinkId, DrinkCategory Category, int Position, int Score);
