namespace WineMatch.Api.Security;

/// <summary>Names of the rate limits of single endpoints (<c>[EnableRateLimiting]</c>), on top of the general cap.</summary>
public static class RateLimitPolicies
{
    public const string Upload = "upload";
    public const string Export = "export";
    public const string PlaceSearch = "place-search";
    public const string PeopleSearch = "people-search";
    public const string CspReport = "csp-report";
}
