using Microsoft.EntityFrameworkCore;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;

namespace WineMatch.Catalog.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly CatalogDbContext _db;

    public PostgresUserDataExportRepository(CatalogDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var proposals = await _db.Drinks.AsNoTracking().Where(d => d.ProposedBy == userId).OrderBy(d => d.CreatedAt).ToListAsync(ct);
        return new UserDataExport(proposals);
    }
}
