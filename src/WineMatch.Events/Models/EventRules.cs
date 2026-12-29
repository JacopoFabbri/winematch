namespace WineMatch.Events.Models;

/// <summary>Who may do what on an event: the rules of PIANO.md, in one place.</summary>
public sealed record EventRules
{
    /// <summary>Public: everyone. Private: the organizer and the people invited.</summary>
    public static bool CanSee(SocialEvent item, string viewerId, bool invited)
    {
        return item.IsPublic || item.IsOrganizer(viewerId) || invited;
    }

    /// <summary>Public: anyone who sees it. Private: the organizer, and the guests when the organizer allows it.</summary>
    public static bool CanInvite(SocialEvent item, string userId, bool invited)
    {
        return item.IsPublic || item.IsOrganizer(userId) || (invited && item.GuestsCanInvite);
    }
}
