using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresAgeDeclarationRepository : IAgeDeclarationRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresAgeDeclarationRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task SaveAsync(AgeDeclaration declaration, CancellationToken ct)
    {
        return _db.UpsertAsync(
            declaration,
            token => _db.AgeDeclarations
                .Where(d => d.UserId == declaration.UserId)
                .ExecuteUpdateAsync(s => s.SetProperty(d => d.BirthDate, declaration.BirthDate).SetProperty(d => d.DeclaredAt, declaration.DeclaredAt), token),
            ct);
    }

    public Task<AgeDeclaration?> GetAsync(string userId, CancellationToken ct)
    {
        return _db.AgeDeclarations.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == userId, ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.AgeDeclarations.Where(d => d.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
