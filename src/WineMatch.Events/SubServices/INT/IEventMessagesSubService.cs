using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

/// <summary>Publishes the changes Notifications needs; a lost message only loses a notification.</summary>
public interface IEventMessagesSubService
{
    Task InvitedAsync(SocialEvent item, EventInvitation invitation, CancellationToken ct);

    /// <summary><paramref name="answer"/> null: the answer was removed.</summary>
    Task AnsweredAsync(SocialEvent item, string userId, EventAnswer? answer, DateTimeOffset now, CancellationToken ct);

    Task CommentedAsync(SocialEvent item, EventComment comment, DateTimeOffset now, CancellationToken ct);

    Task DeletedAsync(Guid eventId, string organizerId, DateTimeOffset now, CancellationToken ct);
}
