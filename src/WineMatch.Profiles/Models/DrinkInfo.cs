using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Models;

/// <summary>
/// What Profiles reads of a catalog drink. The status stays a string: the Catalog owns its values. <c>Listed</c> is the
/// Catalog's verdict on whether the drink can be used (approved, or imported, complete and still in review).
/// </summary>
public sealed record DrinkInfo(Guid Id, DrinkCategory Category, string Status, bool Listed);
