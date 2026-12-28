using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresKeyPackageRepository : IKeyPackageRepository
{
    /// <summary>Two devices adding the same device at once can pick the same package: the loser tries the next one.</summary>
    private const int ClaimAttempts = 5;

    private readonly ChatDbContext _db;

    public PostgresKeyPackageRepository(ChatDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(IReadOnlyList<StoredKeyPackage> packages, CancellationToken ct)
    {
        foreach (var package in packages)
        {
            if (package.IsLastResort)
            {
                await _db.KeyPackages.Where(k => k.DeviceId == package.DeviceId && k.IsLastResort && k.Id != package.Id).ExecuteDeleteAsync(ct);
            }

            await _db.TryInsertAsync(package, ct);
        }
    }

    public async Task<KeyPackageCount> CountAsync(Guid deviceId, CancellationToken ct)
    {
        var available = await _db.KeyPackages.CountAsync(k => k.DeviceId == deviceId && !k.IsLastResort, ct);
        var lastResort = await _db.KeyPackages.AnyAsync(k => k.DeviceId == deviceId && k.IsLastResort, ct);
        return new KeyPackageCount(available, lastResort);
    }

    public async Task<StoredKeyPackage?> ClaimAsync(Guid deviceId, CancellationToken ct)
    {
        for (var attempt = 0; attempt < ClaimAttempts; attempt++)
        {
            var oldest = await _db.KeyPackages.AsNoTracking()
                .Where(k => k.DeviceId == deviceId && !k.IsLastResort)
                .OrderBy(k => k.CreatedAt)
                .ThenBy(k => k.Id)
                .FirstOrDefaultAsync(ct);
            if (oldest is null)
            {
                break;
            }

            // Delete-then-return: only the request that deletes the row gets it.
            if (await _db.KeyPackages.Where(k => k.Id == oldest.Id).ExecuteDeleteAsync(ct) > 0)
            {
                return oldest;
            }
        }

        return await _db.KeyPackages.AsNoTracking().FirstOrDefaultAsync(k => k.DeviceId == deviceId && k.IsLastResort, ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.KeyPackages.Where(k => k.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
