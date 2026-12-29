namespace WineMatch.Api.Models.V1;

public sealed record SaveChatPreferencesV1Request(bool? ReadReceipts, bool? TypingIndicators);
