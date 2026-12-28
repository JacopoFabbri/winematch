namespace WineMatch.Api.Models.Discovery;

/// <summary><see cref="Kind"/>: "Similar" or "Different"; <see cref="Affinity"/> 0-100.</summary>
public sealed record PoolPickDto(string UserId, int Affinity, string Kind);
