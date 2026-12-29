using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

/// <summary>The 18+ self-declaration (see <see cref="AgeDeclaration"/>).</summary>
public interface IAgeDeclarationService
{
    Task<AgeDeclaration> DeclareAsync(string userId, DeclareAgeRequest request, CancellationToken ct);

    Task<AgeDeclaration> GetAsync(string userId, CancellationToken ct);
}
