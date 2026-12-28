namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Tells Notifications about follow requests; a lost event only costs a notification.</summary>
public interface IFollowEventsSubService
{
    Task RequestedAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct);

    Task WithdrawnAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct);
}
