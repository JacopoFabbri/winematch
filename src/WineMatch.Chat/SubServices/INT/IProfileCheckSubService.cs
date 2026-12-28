namespace WineMatch.Chat.SubServices.INT;

public interface IProfileCheckSubService
{
    /// <summary>Throws <c>PROFILE_NOT_FOUND</c> (404) when the user has no profile.</summary>
    Task RequireProfileAsync(string userId, CancellationToken ct);
}
