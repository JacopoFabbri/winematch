using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Checks and cleans the fields of a proposed drink.</summary>
public interface IDrinkDraftSubService
{
    /// <summary>Throws <c>VALIDATION_FAILED</c> (400) with the <c>problems</c> of every invalid field.</summary>
    DrinkDraft Validate(ProposeDrinkRequest request);
}
