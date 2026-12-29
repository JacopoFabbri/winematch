namespace WineMatch.Api.Models.V1;

/// <summary><see cref="Confirm"/> must be true: a guard against a request sent by mistake.</summary>
public sealed record DeleteAccountV1Request(bool Confirm);
