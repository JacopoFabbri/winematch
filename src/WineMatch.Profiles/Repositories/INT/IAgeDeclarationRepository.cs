using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface IAgeDeclarationRepository
{
    /// <summary>Saves the declaration; a new one replaces the previous (birth date and time).</summary>
    Task SaveAsync(AgeDeclaration declaration, CancellationToken ct);

    Task<AgeDeclaration?> GetAsync(string userId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
