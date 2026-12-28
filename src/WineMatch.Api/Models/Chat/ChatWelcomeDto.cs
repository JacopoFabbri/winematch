namespace WineMatch.Api.Models.Chat;

public sealed record ChatWelcomeDto(Guid Id, Guid ConversationId, Guid KeyPackageId, long CommitSeq, long CommitEpoch, byte[] Data);
