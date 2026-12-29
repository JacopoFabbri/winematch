using System.Text.Json.Serialization;

namespace WineMatch.Api.Models.Identity;

/// <summary>The client-credentials token of the gateway's service account.</summary>
public sealed record KeycloakToken([property: JsonPropertyName("access_token")] string AccessToken, [property: JsonPropertyName("expires_in")] int ExpiresIn);
