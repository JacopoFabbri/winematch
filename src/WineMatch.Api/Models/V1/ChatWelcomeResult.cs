namespace WineMatch.Api.Models.V1;

public sealed record ChatWelcomeResult(Guid Id, Guid ChatId, Guid KeyPackageId, long CommitSeq, long CommitEpoch, byte[] Data);
