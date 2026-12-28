namespace WineMatch.Chat.Models;

/// <summary>A chat started from the pool is temporary until the recipient writes back.</summary>
public enum ConversationStatus
{
    Temporary,
    Permanent,
}
