namespace WineMatch.Chat.Models;

/// <summary>A message request after validation.</summary>
public sealed record ValidatedSend(MessageKind Kind, long Epoch, byte[] Data, IReadOnlyList<WelcomeUpload> Welcomes);
