using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>
/// The 18+ check (decided with the product owner, 29/12/2026): a self-declaration, birth date and ticked box, saved
/// in Profiles with date and time. No external provider.
/// </summary>
public interface IAgeVerificationService
{
    /// <summary>
    /// Saves the declaration and grants the user role. Throws VALIDATION_FAILED (400, problems on <c>birthDate</c>
    /// and <c>adult</c>), ACCOUNT_SUSPENDED (403) and IDENTITY_UNAVAILABLE (503, checked before saving anything).
    /// </summary>
    Task DeclareAsync(string userId, DeclareAgeV1Request request, CancellationToken ct);

    /// <summary>Throws AGE_DECLARATION_NOT_FOUND (404) when the user has not declared.</summary>
    Task<AgeDeclarationDto> GetAsync(string userId, CancellationToken ct);
}
