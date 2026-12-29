namespace WineMatch.Api.Models.Identity;

/// <summary>A realm role as the Keycloak admin API reads and writes it.</summary>
public sealed record KeycloakRole(string Id, string Name);
