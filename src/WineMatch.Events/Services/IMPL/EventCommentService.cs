using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.Services.IMPL;

public sealed class EventCommentService : IEventCommentService
{
    private readonly IEventAccessSubService _access;
    private readonly IEventCommentSubService _comments;
    private readonly IEventMessagesSubService _messages;
    private readonly TimeProvider _time;

    public EventCommentService(IEventAccessSubService access, IEventCommentSubService comments, IEventMessagesSubService messages, TimeProvider time)
    {
        _access = access;
        _comments = comments;
        _messages = messages;
        _time = time;
    }

    public async Task<CommentPage> ListAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        await _access.RequireVisibleAsync(eventId, viewerId, ct);
        return await _comments.ListAsync(eventId, PageRequest.Create(page, pageSize), ct);
    }

    public async Task<CommentView> GetAsync(Guid eventId, Guid commentId, string viewerId, CancellationToken ct)
    {
        await _access.RequireVisibleAsync(eventId, viewerId, ct);
        return EventComment.ToView(await _comments.GetAsync(eventId, commentId, ct));
    }

    public async Task<CommentView> AddAsync(Guid eventId, string userId, AddCommentRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var state = await _access.RequireVisibleAsync(eventId, userId, ct);
        var created = await _comments.AddAsync(state.Event, userId, request, now, ct);
        if (created.IsNew)
        {
            await _messages.CommentedAsync(state.Event, created.Comment, now, ct);
        }

        return EventComment.ToView(created.Comment);
    }

    public async Task DeleteAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct)
    {
        var comment = await _comments.GetAsync(eventId, commentId, ct);
        if (!comment.IsBy(userId))
        {
            _comments.RequireOrganizer((await _access.RequireVisibleAsync(eventId, userId, ct)).Event, comment, userId);
        }

        await _comments.DeleteAsync(comment, ct);
    }
}
