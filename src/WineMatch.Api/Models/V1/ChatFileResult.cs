namespace WineMatch.Api.Models.V1;

/// <summary>An encrypted attachment; the key to read it travels inside the MLS message.</summary>
public sealed record ChatFileResult(Guid FileId, long Size);
