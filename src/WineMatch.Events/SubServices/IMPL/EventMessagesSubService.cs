using WineMatch.Events.Models;
using WineMatch.Events.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Events.SubServices.IMPL;

public sealed partial class EventMessagesSubService : IEventMessagesSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<EventMessagesSubService> _logger;

    public EventMessagesSubService(IMessagePublisher publisher, ILogger<EventMessagesSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public Task InvitedAsync(SocialEvent item, EventInvitation invitation, CancellationToken ct)
    {
        var message = new EventInvited(item.Id, item.OrganizerId, invitation.InviterId, invitation.InviteeId, invitation.Source.ToString(), invitation.CreatedAt);
        return PublishAsync(message, item.Id, ct);
    }

    public Task AnsweredAsync(SocialEvent item, string userId, EventAnswer? answer, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new EventAnswered(item.Id, item.OrganizerId, userId, answer?.ToString(), now), item.Id, ct);
    }

    public Task CommentedAsync(SocialEvent item, EventComment comment, DateTimeOffset now, CancellationToken ct)
    {
        // The organizer is not told about their own comment.
        if (item.IsOrganizer(comment.AuthorId))
        {
            return Task.CompletedTask;
        }

        return PublishAsync(new EventCommented(item.Id, item.OrganizerId, comment.Id, comment.AuthorId, now), item.Id, ct);
    }

    public Task DeletedAsync(Guid eventId, string organizerId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new EventDeleted(eventId, organizerId, now), eventId, ct);
    }

    private async Task PublishAsync<T>(T message, Guid eventId, CancellationToken ct) where T : class
    {
        try
        {
            await _publisher.PublishAsync(message, eventId.ToString(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The change is saved: the notification is lost, the group chat is put right the next time someone opens the event.
            LogPublishFailed(ex, typeof(T).Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Message} not published: the notification is lost")]
    private partial void LogPublishFailed(Exception exception, string message);
}
