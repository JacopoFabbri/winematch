namespace WineMatch.Api.Models.V1;

/// <summary>For every chat of the user. Both work both ways: turned off, the user does not see them from the others either.</summary>
public sealed record ChatPreferencesResult(bool ReadReceipts, bool TypingIndicators);
