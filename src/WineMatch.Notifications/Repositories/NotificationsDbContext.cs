using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using WineMatch.Notifications.Models;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Notifications.Repositories;

/// <summary>Schema <c>notifications</c> of the application database: only this service writes it.</summary>
public sealed class NotificationsDbContext : DbContext
{
    public const string Schema = "notifications";

    public DbSet<Notification> Notifications
    {
        get
        {
            return Set<Notification>();
        }
    }

    public DbSet<NotificationPreference> Preferences
    {
        get
        {
            return Set<NotificationPreference>();
        }
    }

    public DbSet<NotificationSettings> Settings
    {
        get
        {
            return Set<NotificationSettings>();
        }
    }

    public DbSet<PushSubscription> PushSubscriptions
    {
        get
        {
            return Set<PushSubscription>();
        }
    }

    public DbSet<VapidKey> VapidKeys
    {
        get
        {
            return Set<VapidKey>();
        }
    }

    public NotificationsDbContext(DbContextOptions<NotificationsDbContext> options) : base(options)
    {
    }

    public static void ConfigureNpgsql(NpgsqlDbContextOptionsBuilder npgsql)
    {
        npgsql.MigrationsHistoryTable("__EFMigrationsHistory", Schema);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.MapProcessedMessages();

        var notification = modelBuilder.Entity<Notification>();
        notification.ToTable("notifications");
        notification.HasKey(n => n.Id);
        notification.Property(n => n.UserId).HasMaxLength(NotificationLimits.UserIdMaxLength);
        notification.Property(n => n.ActorId).HasMaxLength(NotificationLimits.UserIdMaxLength);
        notification.Property(n => n.Type).HasConversion<string>().HasMaxLength(32);
        notification.Property(n => n.GroupKey).HasMaxLength(NotificationLimits.GroupKeyMaxLength);
        notification.Property(n => n.ContentType).HasMaxLength(NotificationLimits.ContentTypeMaxLength);
        notification.HasIndex(n => new { n.UserId, n.GroupKey }).IsUnique();
        // A deleted post takes its notifications with it.
        notification.HasIndex(n => n.PostId);
        notification.HasIndex(n => n.EventId);
        // The bell: newest first, and the unread count.
        notification.HasIndex(n => new { n.UserId, n.CreatedAt });
        notification.HasIndex(n => n.ActorId);

        var preference = modelBuilder.Entity<NotificationPreference>();
        preference.ToTable("preferences");
        preference.HasKey(p => new { p.UserId, p.Type });
        preference.Property(p => p.UserId).HasMaxLength(NotificationLimits.UserIdMaxLength);
        preference.Property(p => p.Type).HasConversion<string>().HasMaxLength(32);

        var settings = modelBuilder.Entity<NotificationSettings>();
        settings.ToTable("settings");
        settings.HasKey(s => s.UserId);
        settings.Property(s => s.UserId).HasMaxLength(NotificationLimits.UserIdMaxLength);
        settings.Property(s => s.Language).HasMaxLength(NotificationLimits.LanguageLength).IsFixedLength();
        settings.Property(s => s.Email).HasMaxLength(NotificationLimits.EmailMaxLength);

        var subscription = modelBuilder.Entity<PushSubscription>();
        subscription.ToTable("push_subscriptions");
        subscription.HasKey(s => s.Id);
        subscription.Property(s => s.UserId).HasMaxLength(NotificationLimits.UserIdMaxLength);
        subscription.Property(s => s.Endpoint).HasMaxLength(NotificationLimits.EndpointMaxLength);
        subscription.HasIndex(s => s.Endpoint).IsUnique();
        subscription.HasIndex(s => s.UserId);

        var vapid = modelBuilder.Entity<VapidKey>();
        vapid.ToTable("vapid_keys");
        vapid.HasKey(v => v.Id);
        vapid.Property(v => v.Id).ValueGeneratedNever();
    }
}
