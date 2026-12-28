namespace WineMatch.Discovery.SubServices.INT;

/// <summary>Publishes the like events for the notifications; a broker failure is logged, the like stays.</summary>
public interface ILikeEventsSubService
{
    Task LikedAsync(string likerId, string targetId, DateTimeOffset now, CancellationToken ct);

    Task UnlikedAsync(string likerId, string targetId, DateTimeOffset now, CancellationToken ct);
}
