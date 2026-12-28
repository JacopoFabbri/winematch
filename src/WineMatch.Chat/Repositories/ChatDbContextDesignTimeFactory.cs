using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WineMatch.Chat.Repositories;

/// <summary>Used by <c>dotnet ef</c> and by the query tests: creating migrations never connects to the database.</summary>
internal sealed class ChatDbContextDesignTimeFactory : IDesignTimeDbContextFactory<ChatDbContext>
{
    private const string PlaceholderConnectionString = "Host=localhost;Database=winematch;Username=design;Password=design";

    public ChatDbContext CreateDbContext(string[] args)
    {
        return new(new DbContextOptionsBuilder<ChatDbContext>().UseNpgsql(PlaceholderConnectionString, ChatDbContext.ConfigureNpgsql).Options);
    }
}
