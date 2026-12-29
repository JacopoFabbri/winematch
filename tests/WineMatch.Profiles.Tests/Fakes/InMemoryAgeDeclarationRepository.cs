using System.Collections.Concurrent;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

public sealed class InMemoryAgeDeclarationRepository : IAgeDeclarationRepository
{
    private readonly ConcurrentDictionary<string, AgeDeclaration> _declarations = new(StringComparer.Ordinal);

    public Task SaveAsync(AgeDeclaration declaration, CancellationToken ct)
    {
        _declarations[declaration.UserId] = declaration;
        return Task.CompletedTask;
    }

    public Task<AgeDeclaration?> GetAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(_declarations.GetValueOrDefault(userId));
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(_declarations.TryRemove(userId, out _) ? 1 : 0);
    }
}
