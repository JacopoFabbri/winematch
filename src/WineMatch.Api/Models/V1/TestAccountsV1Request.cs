namespace WineMatch.Api.Models.V1;

/// <summary>Keycloak ids of Prova and Prova2, created in the console of the production realm.</summary>
public sealed record TestAccountsV1Request(string ProvaUserId, string Prova2UserId);
