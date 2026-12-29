namespace WineMatch.Api.Models.V1;

public sealed record TestAccountsResult(int Profiles, int Entries, int Vintages, int Photos = 0, int Posts = 0, int Events = 0);
