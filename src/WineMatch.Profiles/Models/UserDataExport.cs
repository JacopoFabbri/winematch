namespace WineMatch.Profiles.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The 18+ declaration, the profile, the taste card, follows (both ways), the blocks and reports the user made, the photo metadata,
/// when the account was suspended.
/// </summary>
public sealed record UserDataExport(
    AgeDeclaration? AgeDeclaration,
    Profile? Profile,
    IReadOnlyList<TasteEntry> Entries,
    IReadOnlyList<Vintage> Vintages,
    IReadOnlyList<Follow> Follows,
    IReadOnlyList<Block> Blocks,
    IReadOnlyList<Report> Reports,
    IReadOnlyList<ProfilePhoto> Photos,
    DateTimeOffset? SuspendedAt);
