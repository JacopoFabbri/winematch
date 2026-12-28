using Microsoft.EntityFrameworkCore;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.ServiceDefaults.Persistence;

public static class ProcessedMessageModelExtensions
{
    /// <summary>Table <c>processed_messages</c> in the default schema of a service that consumes messages.</summary>
    public static ModelBuilder MapProcessedMessages(this ModelBuilder modelBuilder)
    {
        var message = modelBuilder.Entity<ProcessedMessage>();
        message.ToTable("processed_messages");
        message.HasKey(m => m.Key);
        message.Property(m => m.Key).HasMaxLength(ProcessedMessage.KeyMaxLength);
        // The cleanup deletes by age.
        message.HasIndex(m => m.ProcessedAt);
        return modelBuilder;
    }
}
