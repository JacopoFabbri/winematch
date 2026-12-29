using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IAgeDeclarationSubService
{
    /// <summary>
    /// Checks and saves the declaration. VALIDATION_FAILED (400) with problems: <c>birthDate</c> Required or
    /// OutOfRange (under 18, over the maximum age, in the future), <c>adult</c> Required (box not ticked).
    /// </summary>
    Task<AgeDeclaration> DeclareAsync(string userId, DeclareAgeRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>The user's declaration; AGE_DECLARATION_NOT_FOUND (404) when there is none.</summary>
    Task<AgeDeclaration> GetAsync(string userId, CancellationToken ct);
}
