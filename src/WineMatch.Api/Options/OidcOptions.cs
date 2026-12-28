using System.ComponentModel.DataAnnotations;

namespace WineMatch.Api.Options;

/// <summary>Confidential OIDC client of the gateway in the Keycloak realm.</summary>
public sealed class OidcOptions
{
    public const string SectionName = "Oidc";

    /// <summary>Realm URL as the browser sees it (e.g. <c>http://localhost:8080/realms/WineMatch</c>): it is the token issuer.</summary>
    [Required, Url]
    public string Authority { get; set; } = string.Empty;

    [Required]
    public string ClientId { get; set; } = string.Empty;

    /// <summary>Secret of the confidential client; never in appsettings (Aspire parameter or environment variable).</summary>
    [Required]
    public string ClientSecret { get; set; } = string.Empty;

    /// <summary>Only the development Keycloak runs on plain HTTP.</summary>
    public bool RequireHttpsMetadata { get; set; } = true;
}
