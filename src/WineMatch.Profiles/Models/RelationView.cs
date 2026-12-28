namespace WineMatch.Profiles.Models;

/// <summary>
/// How a viewer stands towards a profile: <see cref="Outgoing"/> is the viewer's follow of the owner, <see cref="Incoming"/>
/// the owner's follow of the viewer ("None", "Pending" or "Accepted"). Personal photos and posts are for the owner and
/// the accepted followers.
/// </summary>
public sealed record RelationView(string Outgoing, string Incoming, bool CanSeePrivate)
{
    public const string None = "None";

    public static RelationView Create(string viewerId, string ownerId, Follow? outgoing, Follow? incoming)
    {
        var isOwner = string.Equals(viewerId, ownerId, StringComparison.Ordinal);
        var canSee = isOwner || outgoing?.Status == FollowStatus.Accepted;
        return new RelationView(NameOf(outgoing), NameOf(incoming), canSee);
    }

    private static string NameOf(Follow? follow)
    {
        return follow is null ? None : follow.Status.ToString();
    }
}
