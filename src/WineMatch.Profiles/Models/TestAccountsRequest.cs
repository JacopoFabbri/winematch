namespace WineMatch.Profiles.Models;

/// <summary>Keycloak ids of the accounts Prova and Prova2, created by the admin in the console.</summary>
public sealed record TestAccountsRequest(string ProvaUserId, string Prova2UserId);
