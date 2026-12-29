namespace WineMatch.Api.Models.V1;

/// <summary>The browser navigates to <see cref="RedirectUrl"/>: the provider, or the home when the account already has access.</summary>
public sealed record AgeVerificationStartResult(string RedirectUrl);
