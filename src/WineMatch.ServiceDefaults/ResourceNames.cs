namespace WineMatch.ServiceDefaults;

/// <summary>
/// Aspire resource names, shared by the AppHost and the services so that connection strings and
/// service discovery addresses (<c>https+http://&lt;name&gt;</c>) never drift apart.
/// </summary>
public static class ResourceNames
{
    public const string Keycloak = "keycloak";
    public const string Mailpit = "mailpit";
    public const string Postgres = "postgres";
    public const string RabbitMq = "rabbitmq";

    /// <summary>The one application database: every service has its own schema in it and writes only there.</summary>
    public const string Database = "winematch";

    public const string Catalog = "catalog";
    public const string Profiles = "profiles";
    public const string Discovery = "discovery";
    public const string Chat = "chat";
    public const string Notifications = "notifications";

    public const string Social = "social";
    public const string Events = "events";

    public const string Api = "api";
    public const string Web = "web";

    public const string KeycloakRealm = "WineMatch";
}
