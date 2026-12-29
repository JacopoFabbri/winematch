namespace WineMatch.Catalog.Models;

/// <summary>Wrapper of the pending label photos: an internal endpoint never answers a bare collection of records.</summary>
public sealed record LabelImageTaskList(IReadOnlyList<LabelImageTask> Items);
