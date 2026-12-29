using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface IProfileRepository
{
    Task<Profile?> GetAsync(string userId, CancellationToken ct);

    /// <summary>Creates the profile or replaces its fields (the creation time stays).</summary>
    Task<Profile> SaveAsync(Profile profile, CancellationToken ct);

    /// <summary>Inserts the profile if the user has none; false if one was already there (left unchanged).</summary>
    Task<bool> AddIfMissingAsync(Profile profile, CancellationToken ct);

    Task<List<Profile>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct);

    /// <summary>
    /// The profiles whose name contains the text (any case), those starting with it first; without
    /// <paramref name="excludedUserIds"/> and the suspended accounts.
    /// </summary>
    Task<List<Profile>> SearchByNameAsync(string text, IReadOnlyList<string> excludedUserIds, int limit, CancellationToken ct);

    /// <summary>The profiles changed after the cursor (<paramref name="changedAt"/>, <paramref name="userId"/>), oldest first.</summary>
    Task<List<Profile>> ListChangedAfterAsync(DateTimeOffset changedAt, string userId, int limit, CancellationToken ct);

    /// <summary>Moves <see cref="Profile.ChangedAt"/> to <paramref name="now"/>; false if the user has no profile.</summary>
    Task<bool> TouchAsync(string userId, DateTimeOffset now, CancellationToken ct);

    Task<int> DeleteAsync(string userId, CancellationToken ct);
}
