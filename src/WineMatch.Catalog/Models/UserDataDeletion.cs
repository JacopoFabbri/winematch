namespace WineMatch.Catalog.Models;

/// <summary>
/// What the deletion of a user removed: the proposals still pending or rejected are deleted, the approved ones stay
/// in the catalog without the proposer.
/// </summary>
public sealed record UserDataDeletion(int Deleted, int Anonymized);
