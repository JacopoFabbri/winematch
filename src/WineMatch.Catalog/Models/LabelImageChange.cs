namespace WineMatch.Catalog.Models;

/// <summary>The photo replaced by a new one: the gateway deletes its files.</summary>
public sealed record LabelImageChange(Guid? PreviousImageId);
