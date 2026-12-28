namespace WineMatch.Api.Models.V1;

/// <summary><paramref name="Decision"/>: "Approve" or "Reject".</summary>
public sealed record ReviewDrinkV1Request(string Decision);
