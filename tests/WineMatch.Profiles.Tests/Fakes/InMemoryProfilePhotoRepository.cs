using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

public sealed class InMemoryProfilePhotoRepository : IProfilePhotoRepository
{
    private readonly object _gate = new();
    private readonly List<ProfilePhoto> _photos = [];

    public Task<IReadOnlyList<ProfilePhoto>> ListAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<ProfilePhoto> list = _photos.Where(p => p.UserId == userId).OrderBy(p => p.Position).ToList();
            return Task.FromResult(list);
        }
    }

    public Task<ProfilePhoto?> FindAsync(Guid photoId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_photos.Find(p => p.Id == photoId));
        }
    }

    public Task<ProfilePhoto?> AddAsync(string userId, AddProfilePhotoRequest request, int max, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            var existing = _photos.Find(p => p.Id == request.Id && p.UserId == userId);
            if (existing is not null)
            {
                return Task.FromResult<ProfilePhoto?>(existing);
            }

            var count = _photos.Count(p => p.UserId == userId);
            if (count >= max)
            {
                return Task.FromResult<ProfilePhoto?>(null);
            }

            var photo = ProfilePhoto.Create(userId, request, count, now);
            _photos.Add(photo);
            return Task.FromResult<ProfilePhoto?>(photo);
        }
    }

    public Task<ProfilePhoto?> DeleteAsync(string userId, Guid photoId, CancellationToken ct)
    {
        lock (_gate)
        {
            var photo = _photos.Find(p => p.Id == photoId && p.UserId == userId);
            if (photo is null)
            {
                return Task.FromResult<ProfilePhoto?>(null);
            }

            _photos.Remove(photo);
            Renumber(userId, _photos.Where(p => p.UserId == userId).OrderBy(p => p.Position).ToList());
            return Task.FromResult<ProfilePhoto?>(photo);
        }
    }

    public Task<bool> MakePrimaryAsync(string userId, Guid photoId, CancellationToken ct)
    {
        lock (_gate)
        {
            var photo = _photos.Find(p => p.Id == photoId && p.UserId == userId);
            if (photo is null)
            {
                return Task.FromResult(false);
            }

            var ordered = _photos.Where(p => p.UserId == userId && p.Id != photoId).OrderBy(p => p.Position).ToList();
            ordered.Insert(0, photo);
            Renumber(userId, ordered);
            return Task.FromResult(true);
        }
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_photos.RemoveAll(p => p.UserId == userId));
        }
    }

    private void Renumber(string userId, List<ProfilePhoto> ordered)
    {
        _photos.RemoveAll(p => p.UserId == userId);
        _photos.AddRange(ordered.Select((p, i) => p with { Position = i }));
    }
}
