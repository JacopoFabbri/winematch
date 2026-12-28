namespace WineMatch.Chat.Models;

public sealed record WelcomeView(Guid Id, Guid ConversationId, Guid KeyPackageId, long CommitSeq, long CommitEpoch, byte[] Data);
