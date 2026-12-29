using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.SubServices.IMPL;

public sealed class UserDataSubService : IUserDataSubService
{
    private readonly IEventRepository _events;
    private readonly IEventCommentRepository _comments;

    public UserDataSubService(IEventRepository events, IEventCommentRepository comments)
    {
        _events = events;
        _comments = comments;
    }

    public async Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct)
    {
        var comments = await _comments.DeleteUserAsync(userId, ct);
        var deleted = await _events.DeleteUserAsync(userId, ct);
        return new UserDataDeletion(deleted.Events, deleted.Invitations, deleted.Answers, comments, deleted.PoolSeen, deleted.PhotoIds);
    }
}
