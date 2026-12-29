using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Events.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class EventsDbContextDesignTimeFactory : IDesignTimeDbContextFactory<EventsDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public EventsDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<EventsDbContext>().UseNpgsql(PlaceholderConnectionString, EventsDbContext.ConfigureNpgsql).Options);
    }
}
