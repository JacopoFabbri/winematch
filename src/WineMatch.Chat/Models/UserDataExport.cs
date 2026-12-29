namespace WineMatch.Chat.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The chats of the user with their participants, the user's browsers (devices), events sent in chat, files sent, the list of messages sent and the chat preferences. The read times of the other participants are left out: they may have turned the read receipts off. The content of messages and files is end-to-end encrypted: the server cannot read it, so it is not here.
/// </summary>
public sealed record UserDataExport(
    IReadOnlyList<Conversation> Conversations,
    IReadOnlyList<Participant> Participants,
    IReadOnlyList<ExportedMessage> MessagesSent,
    IReadOnlyList<ConversationEvent> EventsSent,
    IReadOnlyList<ChatFile> FilesSent,
    IReadOnlyList<Device> Devices,
    ChatPreferences? Preferences);
