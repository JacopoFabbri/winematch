namespace WineMatch.Events.Models;

/// <summary>An event the viewer may see, with their invitation and answer.</summary>
public sealed record ViewerState(SocialEvent Event, EventInvitation? Invitation, EventResponse? Response)
{
    public bool IsInvited
    {
        get
        {
            return Invitation is not null;
        }
    }
}
