using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Profiles.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class ProfilesDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ProfilesDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public ProfilesDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<ProfilesDbContext>().UseNpgsql(PlaceholderConnectionString, ProfilesDbContext.ConfigureNpgsql).Options);
    }
}
