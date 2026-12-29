namespace WineMatch.Api.Models.Account;

/// <summary>A stored file of the user (a photo) and its path inside the download.</summary>
public sealed record ExportedFile(string Path, string Key);
