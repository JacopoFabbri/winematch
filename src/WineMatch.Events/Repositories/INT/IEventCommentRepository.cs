using WineMatch.Events.Models;

namespace WineMatch.Events.Repositories.INT;

public interface IEventCommentRepository
{
    Task<bool> TryAddAsync(EventComment comment, CancellationToken ct);

    Task<EventComment?> GetAsync(Guid commentId, CancellationToken ct);

    Task<(IReadOnlyList<EventComment> Items, int Total)> ListAsync(Guid eventId, PageRequest page, CancellationToken ct);

    Task<bool> DeleteAsync(Guid commentId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
