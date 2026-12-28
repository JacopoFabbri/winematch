namespace WineMatch.Chat.Models;

/// <summary>What a chat message changed: the first message of the starter, the first reply of the recipient.</summary>
public sealed record ApplicationTransition(bool Started, bool BecamePermanent)
{
    public static readonly ApplicationTransition None = new(false, false);
}
