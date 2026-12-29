namespace WineMatch.Api.Models.V1;

/// <summary>The answers per kind, the people invited and the comments.</summary>
public sealed record EventCountsResult(int Going, int Maybe, int NotGoing, int Invited, int Comments);
