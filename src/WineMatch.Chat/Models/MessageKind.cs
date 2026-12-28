namespace WineMatch.Chat.Models;

/// <summary>
/// The MLS wire messages kept by the delivery service: a commit changes the group (members, keys) and moves it to
/// the next epoch; an application message is a chat message, opaque to the server.
/// </summary>
public enum MessageKind
{
    Application,
    Commit,
}
