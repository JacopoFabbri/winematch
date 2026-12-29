namespace WineMatch.Api.Models.Security;

/// <summary>
/// What a browser reported against the Content-Security-Policy: the directive, what it blocked (origin and path,
/// never the query) and the page path. Nothing about the user.
/// </summary>
public sealed record CspViolation(string Directive, string Blocked, string Page);
