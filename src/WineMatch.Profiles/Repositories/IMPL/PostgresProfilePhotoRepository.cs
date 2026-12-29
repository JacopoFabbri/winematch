using System.Data;
using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresProfilePhotoRepository : IProfilePhotoRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresProfilePhotoRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ProfilePhoto>> ListAsync(string userId, CancellationToken ct)
    {
        return await _db.Photos.AsNoTracking().Where(p => p.UserId == userId).OrderBy(p => p.Position).ToListAsync(ct);
    }

    public Task<ProfilePhoto?> FindAsync(Guid photoId, CancellationToken ct)
    {
        return _db.Photos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == photoId, ct);
    }

    public Task<ProfilePhoto?> AddAsync(string userId, AddProfilePhotoRequest request, int max, DateTimeOffset now, CancellationToken ct)
    {
        return InTransactionAsync(c => AddInTransactionAsync(userId, request, max, now, c), ct);
    }

    public Task<ProfilePhoto?> DeleteAsync(string userId, Guid photoId, CancellationToken ct)
    {
        return InTransactionAsync(c => DeleteInTransactionAsync(userId, photoId, c), ct);
    }

    public Task<bool> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct)
    {
        return InTransactionAsync(c => MakePrimaryInTransactionAsync(userId, photoId, c), ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Photos.Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);
    }

    private async Task<ProfilePhoto?> AddInTransactionAsync(string userId, AddProfilePhotoRequest request, int max, DateTimeOffset now, CancellationToken ct)
    {
        var existing = await _db.Photos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == request.Id && p.UserId == userId, ct);
        if (existing is not null)
        {
            return existing;
        }

        var count = await _db.Photos.CountAsync(p => p.UserId == userId, ct);
        if (count >= max)
        {
            return null;
        }

        var photo = ProfilePhoto.Create(userId, request, count, now);
        _db.Photos.Add(photo);
        await _db.SaveChangesAsync(ct);
        return photo;
    }

    private async Task<ProfilePhoto?> DeleteInTransactionAsync(string userId, Guid photoId, CancellationToken ct)
    {
        var photo = await _db.Photos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == photoId && p.UserId == userId, ct);
        if (photo is null)
        {
            return null;
        }

        await _db.Photos.Where(p => p.Id == photoId).ExecuteDeleteAsync(ct);
        await _db.Photos
            .Where(p => p.UserId == userId && p.Position > photo.Position)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Position, p => p.Position - 1), ct);
        return photo;
    }

    private async Task<bool> MakePrimaryInTransactionAsync(string userId, Guid photoId, CancellationToken ct)
    {
        var photo = await _db.Photos.AsNoTracking().FirstOrDefaultAsync(p => p.Id == photoId && p.UserId == userId, ct);
        if (photo is null)
        {
            return false;
        }

        await _db.Photos
            .Where(p => p.UserId == userId && p.Position < photo.Position)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.Position, p => p.Position + 1), ct);
        await _db.Photos.Where(p => p.Id == photoId).ExecuteUpdateAsync(s => s.SetProperty(p => p.Position, 0), ct);
        return true;
    }

    /// <summary>
    /// Serializable transaction inside the execution strategy: the positions of a user's photos stay a sequence even
    /// with two uploads at once (a serialization failure is transient and the whole unit is retried).
    /// </summary>
    private Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => RunInTransactionAsync(operation, c), ct);
    }

    private async Task<T> RunInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await operation(ct);
        await transaction.CommitAsync(ct);
        _db.ChangeTracker.Clear();
        return result;
    }
}
