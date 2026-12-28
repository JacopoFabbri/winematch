namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Tells Discovery that what the pool reads of a user changed.</summary>
public interface IProfileChangeSubService
{
    /// <summary>
    /// Moves the change cursor of the profile (taste card changes) and publishes <c>ProfileChanged</c>. A broker
    /// failure is only logged: the periodic sync of Discovery reads the change from the cursor anyway.
    /// </summary>
    Task TouchAsync(string userId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Publishes <c>ProfileChanged</c> for a change that already moved the cursor (profile saved or deleted).</summary>
    Task PublishAsync(string userId, DateTimeOffset now, CancellationToken ct);
}
