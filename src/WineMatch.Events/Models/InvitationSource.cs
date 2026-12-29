namespace WineMatch.Events.Models;

/// <summary>
/// How an invitation arrived: from a card of the pool (it is in a chat) or forwarded from the event page (it is in
/// "Invitations received").
/// </summary>
public enum InvitationSource
{
    Pool,
    Forward,
}
