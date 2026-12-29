namespace WineMatch.Profiles.Models;

/// <summary>
/// An account closed by an admin after a report. The record is the truth, not the role in the identity provider: the
/// role also lives in the session cookies already given out, and the 18+ declaration would grant it again. It goes with
/// the account (deletion); the export says when, not who decided.
/// </summary>
public sealed record Suspension
{
    public required string UserId { get; init; }

    public required string SuspendedBy { get; init; }

    public required DateTimeOffset SuspendedAt { get; init; }

    public static Suspension Create(string userId, string suspendedBy, DateTimeOffset now)
    {
        return new() { UserId = userId, SuspendedBy = suspendedBy, SuspendedAt = now };
    }
}
