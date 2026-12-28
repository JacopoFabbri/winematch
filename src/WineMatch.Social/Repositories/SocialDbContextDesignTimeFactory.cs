using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Social.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class SocialDbContextDesignTimeFactory : IDesignTimeDbContextFactory<SocialDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public SocialDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<SocialDbContext>().UseNpgsql(PlaceholderConnectionString, SocialDbContext.ConfigureNpgsql).Options);
    }
}
