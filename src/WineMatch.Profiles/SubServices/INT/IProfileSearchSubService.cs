using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Finds a user by display name, to invite them to an event.</summary>
public interface IProfileSearchSubService
{
    /// <summary>
    /// A few users whose name contains the text, those starting with it first; empty for a text too short or too long.
    /// Never the viewer, a suspended account or someone in a block with the viewer (either direction).
    /// </summary>
    Task<IReadOnlyList<ProfileMatch>> SearchAsync(string viewerId, string? text, CancellationToken ct);
}
