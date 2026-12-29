using Microsoft.EntityFrameworkCore;
using WineMatch.Events.Repositories;
using WineMatch.Events.Repositories.IMPL;
using WineMatch.Events.Repositories.INT;
using WineMatch.Events.Services.IMPL;
using WineMatch.Events.Services.INT;
using WineMatch.Events.SubServices.IMPL;
using WineMatch.Events.SubServices.INT;
using WineMatch.ServiceDefaults;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Persistence;

var builder = WebApplication.CreateBuilder(args);

// Shared bootstrap: telemetry, health checks, service discovery, ProblemDetails with error codes.
builder.AddServiceDefaults();

// Internal API only: the browser never reaches this service, the gateway does.
builder.Services.AddControllers();

// Infrastructure: schema "events" of the application database (the Aspire integration adds health check and retries).
builder.AddNpgsqlDbContext<EventsDbContext>(ResourceNames.Database, configureDbContextOptions: ConfigureDbContext);
builder.Services.AddSingleton(TimeProvider.System);

// Repositories, sub-services and services. Events reads no other service: the gateway checks profiles and starts chats.
builder.Services.AddScoped<IEventRepository, PostgresEventRepository>();
builder.Services.AddScoped<IEventGuestRepository, PostgresEventGuestRepository>();
builder.Services.AddScoped<IEventCommentRepository, PostgresEventCommentRepository>();
builder.Services.AddSingleton<IEventDraftSubService, EventDraftSubService>();
builder.Services.AddScoped<IEventStoreSubService, EventStoreSubService>();
builder.Services.AddScoped<IEventAccessSubService, EventAccessSubService>();
builder.Services.AddScoped<IEventGuestSubService, EventGuestSubService>();
builder.Services.AddScoped<IEventCommentSubService, EventCommentSubService>();
builder.Services.AddScoped<IEventMessagesSubService, EventMessagesSubService>();
builder.Services.AddScoped<IUserDataSubService, UserDataSubService>();
builder.Services.AddScoped<IEventService, EventService>();
builder.Services.AddScoped<IEventGuestService, EventGuestService>();
builder.Services.AddScoped<IEventCommentService, EventCommentService>();
builder.Services.AddScoped<IEventsMaintenanceService, EventsMaintenanceService>();
builder.Services.AddScoped<IUserDataExportRepository, PostgresUserDataExportRepository>();
builder.Services.AddScoped<IUserDataExportSubService, UserDataExportSubService>();
builder.Services.AddScoped<IUserDataExportService, UserDataExportService>();

// Messaging: invitations, answers, comments and deletions go to Notifications (Events has no consumers).
builder.AddWineMatchMessaging();

var app = builder.Build();

await app.MigrateDatabaseAsync<EventsDbContext>();

app.UseServiceDefaults();
app.MapControllers();

await app.RunAsync();

static void ConfigureDbContext(DbContextOptionsBuilder options)
{
    options.UseNpgsql(EventsDbContext.ConfigureNpgsql);
}

/// <summary>Entry point, exposed to <c>WebApplicationFactory</c> in the tests.</summary>
public partial class Program;
