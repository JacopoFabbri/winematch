namespace WineMatch.Chat.Models;

/// <summary>A message the user sent, in an export: when and where, never the encrypted bytes.</summary>
public sealed record ExportedMessage(long Seq, Guid ConversationId, MessageKind Kind, DateTimeOffset SentAt);
