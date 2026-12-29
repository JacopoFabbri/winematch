// Local development: PostgreSQL, RabbitMQ and Keycloak (with a fake mail server) in containers, the services as projects (breakpoints with the
// IDE debugger), the Angular dev server, all in the Aspire dashboard. Started with `dotnet run` from this folder.
using System.Globalization;
using WineMatch.ServiceDefaults;

var builder = DistributedApplication.CreateBuilder(args);

// Fixed ports: Keycloak's address is the issuer of the tokens and the site's origin is in the realm's redirect URIs,
// so the browser and the gateway must see the same values. Chosen so that they do not collide with the other
// projects of the machine (MyWatchList uses 8080 and 4200).
const int KeycloakPort = 8180;
const int WebPort = 4300;
const string WebClientId = "winematch-web";

// Fixed Keycloak ids of the dev test accounts (Realms/WineMatch-realm.json): Profiles loads their data at startup.
const string ProvaUserId = "a0d6f0c2-5f0e-4b1e-9c1a-7f1e2b3c4d01";
const string Prova2UserId = "a0d6f0c2-5f0e-4b1e-9c1a-7f1e2b3c4d02";

// Aspire serves Keycloak over HTTPS with the ASP.NET development certificate (`dotnet dev-certs https --trust`).
var keycloakIssuer = string.Create(
    CultureInfo.InvariantCulture,
    $"https://localhost:{KeycloakPort}/realms/{ResourceNames.KeycloakRealm}");

// Development secrets: generated on the first run and persisted in the AppHost user-secrets, never in versioned files.
// The passwords of the test users are in the dashboard (Parameters) or in `dotnet user-secrets list`.
var keycloakAdminPassword = GeneratedSecret(builder, "keycloak-admin-password");
var webClientSecret = GeneratedSecret(builder, "web-client-secret");
var testUserPassword = GeneratedSecret(builder, "test-user-password");

// Fake SMTP server with a web inbox: the dev realm sends its emails (verification, password reset) here.
var mailpit = builder.AddContainer(ResourceNames.Mailpit, "axllent/mailpit", "latest")
    .WithEndpoint(targetPort: 1025, name: "smtp")
    .WithHttpEndpoint(targetPort: 8025, name: "http");

// The realm is imported from Realms/WineMatch-realm.json only if it does not exist yet; its secrets reach the file
// through the ${...} placeholders.
var keycloak = builder.AddKeycloak(ResourceNames.Keycloak, port: KeycloakPort, adminPassword: keycloakAdminPassword)
    .WithImageTag("26.6")
    .WithDataVolume("winematch-aspire-keycloak")
    .WithRealmImport("./Realms")
    .WaitFor(mailpit)
    .WithEnvironment("WM_WEB_CLIENT_SECRET", webClientSecret)
    .WithEnvironment("WM_TEST_USER_PASSWORD", testUserPassword);

// One application database: every service migrates and writes only its own schema.
var database = builder.AddPostgres(ResourceNames.Postgres)
    .WithImageTag("17-alpine")
    .WithDataVolume("winematch-aspire-postgres")
    .AddDatabase(ResourceNames.Database);

// The broker of the events between services (profiles, likes, chats, notifications); the management UI is linked in the dashboard.
var rabbitmq = builder.AddRabbitMQ(ResourceNames.RabbitMq)
    .WithDataVolume("winematch-aspire-rabbitmq")
    .WithManagementPlugin();

// The catalog imports a small sample of the open sources (Open Food Facts, Wikidata) once a month per database:
// enough to see imported drinks and their label photos without downloading the whole of Europe in development.
var catalog = builder.AddDotnetProject(ResourceNames.Catalog, "../WineMatch.Catalog/WineMatch.Catalog.csproj")
    .WithReference(database)
    .WithEnvironment("Catalog__Import__Enabled", "true")
    .WithEnvironment("Catalog__Import__MaxPerCategory", "60")
    .WaitFor(database);

var profiles = builder.AddDotnetProject(ResourceNames.Profiles, "../WineMatch.Profiles/WineMatch.Profiles.csproj")
    .WithReference(database)
    .WithReference(catalog)
    .WithEnvironment("TestAccounts__ProvaUserId", ProvaUserId)
    .WithEnvironment("TestAccounts__Prova2UserId", Prova2UserId)
    .WithReference(rabbitmq)
    .WaitFor(database)
    .WaitFor(rabbitmq)
    .WaitFor(catalog);

var discovery = builder.AddDotnetProject(ResourceNames.Discovery, "../WineMatch.Discovery/WineMatch.Discovery.csproj")
    .WithReference(database)
    .WithReference(rabbitmq)
    .WithReference(catalog)
    .WithReference(profiles)
    .WaitFor(database)
    .WaitFor(rabbitmq)
    .WaitFor(profiles);

// The end-to-end encrypted chats (MLS delivery service): it relays what it cannot read and expires the temporary chats.
var chat = builder.AddDotnetProject(ResourceNames.Chat, "../WineMatch.Chat/WineMatch.Chat.csproj")
    .WithReference(database)
    .WithReference(rabbitmq)
    .WithReference(profiles)
    .WaitFor(database)
    .WaitFor(rabbitmq)
    .WaitFor(profiles);

// In-app, push and email notifications; in development the emails land in the Mailpit inbox (plain SMTP, no login).
var notifications = builder.AddDotnetProject(ResourceNames.Notifications, "../WineMatch.Notifications/WineMatch.Notifications.csproj")
    .WithReference(database)
    .WithReference(rabbitmq)
    .WithReference(profiles)
    .WithEnvironment("Notifications__SiteUrl", string.Create(CultureInfo.InvariantCulture, $"http://localhost:{WebPort}"))
    .WithEnvironment("Email__Host", "localhost")
    .WithEnvironment("Email__Port", mailpit.GetEndpoint("smtp").Property(EndpointProperty.Port))
    .WithEnvironment("Email__EnableSsl", "false")
    .WaitFor(database)
    .WaitFor(rabbitmq)
    .WaitFor(mailpit)
    .WaitFor(profiles);

// Tasting posts, their tags, likes and comments; Profiles says who follows whom, Catalog which drinks exist.
var social = builder.AddDotnetProject(ResourceNames.Social, "../WineMatch.Social/WineMatch.Social.csproj")
    .WithReference(database)
    .WithReference(rabbitmq)
    .WithReference(profiles)
    .WithReference(catalog)
    .WaitFor(database)
    .WaitFor(rabbitmq)
    .WaitFor(profiles);

// Events, their invitations, answers and comments; the gateway checks the profiles and stores the photos.
var events = builder.AddDotnetProject(ResourceNames.Events, "../WineMatch.Events/WineMatch.Events.csproj")
    .WithReference(database)
    .WithReference(rabbitmq)
    .WaitFor(database)
    .WaitFor(rabbitmq);

// The encrypted chat attachments and the photos: a folder of the user profile, outside the repository, kept across runs.
var chatFilesPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WineMatch", "dev-files");

// Endpoint from launchSettings.json (http://localhost:5180). The gateway runs on the host like the browser, so both
// reach Keycloak at the same address.
var api = builder.AddDotnetProject(ResourceNames.Api, "../WineMatch.Api/WineMatch.Api.csproj")
    .WithEnvironment("Oidc__Authority", keycloakIssuer)
    .WithEnvironment("Oidc__ClientId", WebClientId)
    .WithEnvironment("Oidc__ClientSecret", webClientSecret)
    // The service account of winematch-web (realm file) deletes accounts and grants the role after the 18+ check.
    .WithEnvironment("IdentityAdmin__Enabled", "true")
    // No real 18+ provider yet (PIANO, open point): the development one says "adult" without checking.
    .WithEnvironment("AgeVerification__Provider", "Development")
    .WithReference(catalog)
    .WithReference(profiles)
    .WithReference(discovery)
    .WithReference(chat)
    .WithReference(notifications)
    .WithReference(social)
    .WithReference(events)
    .WithReference(rabbitmq)
    .WithEnvironment("TestAccounts__ProvaUserId", ProvaUserId)
    .WithEnvironment("TestAccounts__Prova2UserId", Prova2UserId)
    .WithEnvironment("FileStorage__Driver", "Local")
    .WithEnvironment("FileStorage__Local__RootPath", chatFilesPath)
    .WaitFor(keycloak)
    .WaitFor(rabbitmq)
    .WaitFor(catalog)
    .WaitFor(profiles)
    .WaitFor(discovery)
    .WaitFor(chat)
    .WaitFor(notifications)
    .WaitFor(social)
    .WaitFor(events);

// Fixed origin http://localhost:4300 (in the realm's redirect URIs); the dev server proxies /api to the gateway, so the
// browser sees one origin and the session cookie works without CORS.
builder.AddJavaScriptApp(ResourceNames.Web, "../../web", "start")
    .WithNpm(install: true)
    .WithHttpEndpoint(port: WebPort, isProxied: false)
    .WithEnvironment("WM_API_URL", api.GetEndpoint("http"))
    .WaitFor(api);

await builder.Build().RunAsync();

static IResourceBuilder<ParameterResource> GeneratedSecret(IDistributedApplicationBuilder builder, string name)
{
    return builder.AddParameter(name, new GenerateParameterDefault { MinLength = 24, Special = false }, secret: true, persist: true);
}
