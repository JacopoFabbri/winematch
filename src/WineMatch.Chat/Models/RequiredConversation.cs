namespace WineMatch.Chat.Models;

/// <summary>A chat the user takes part in, with its participants.</summary>
public sealed record RequiredConversation(Conversation Conversation, IReadOnlyList<Participant> Participants)
{
    public IReadOnlyList<string> ParticipantIds
    {
        get
        {
            return Participants.Select(UserIdOf).ToList();
        }
    }

    private static string UserIdOf(Participant participant)
    {
        return participant.UserId;
    }
}
