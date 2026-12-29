using Microsoft.EntityFrameworkCore;
using Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure;
using WineMatch.Chat.Models;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Repositories;

/// <summary>Schema <c>chat</c> of the application database: only this service writes it.</summary>
public sealed class ChatDbContext : DbContext
{
    public const string Schema = "chat";

    public DbSet<Device> Devices
    {
        get
        {
            return Set<Device>();
        }
    }

    public DbSet<StoredKeyPackage> KeyPackages
    {
        get
        {
            return Set<StoredKeyPackage>();
        }
    }

    public DbSet<Conversation> Conversations
    {
        get
        {
            return Set<Conversation>();
        }
    }

    public DbSet<ConversationEvent> ConversationEvents
    {
        get
        {
            return Set<ConversationEvent>();
        }
    }

    public DbSet<Participant> Participants
    {
        get
        {
            return Set<Participant>();
        }
    }

    public DbSet<MlsMessage> Messages
    {
        get
        {
            return Set<MlsMessage>();
        }
    }

    public DbSet<PendingWelcome> Welcomes
    {
        get
        {
            return Set<PendingWelcome>();
        }
    }

    public DbSet<ChatFile> Files
    {
        get
        {
            return Set<ChatFile>();
        }
    }

    public DbSet<ChatPreferences> Preferences
    {
        get
        {
            return Set<ChatPreferences>();
        }
    }

    public ChatDbContext(DbContextOptions<ChatDbContext> options) : base(options)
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

        var device = modelBuilder.Entity<Device>();
        device.ToTable("devices");
        device.HasKey(d => d.DeviceId);
        device.Property(d => d.UserId).HasMaxLength(ChatLimits.UserIdMaxLength);
        device.HasIndex(d => d.UserId);

        var keyPackage = modelBuilder.Entity<StoredKeyPackage>();
        keyPackage.ToTable("key_packages");
        keyPackage.HasKey(k => k.Id);
        keyPackage.Property(k => k.UserId).HasMaxLength(ChatLimits.UserIdMaxLength);
        keyPackage.HasOne<Device>().WithMany().HasForeignKey(k => k.DeviceId).OnDelete(DeleteBehavior.Cascade);
        // Claim: the oldest single-use package of a device first.
        keyPackage.HasIndex(k => new { k.DeviceId, k.IsLastResort, k.CreatedAt });

        var conversation = modelBuilder.Entity<Conversation>();
        conversation.ToTable("conversations");
        conversation.HasKey(c => c.Id);
        conversation.Property(c => c.DirectKey).HasMaxLength((ChatLimits.UserIdMaxLength * 2) + 1);
        conversation.Property(c => c.Status).HasConversion<string>().HasMaxLength(16);
        conversation.Property(c => c.StartedBy).HasMaxLength(ChatLimits.UserIdMaxLength);
        conversation.HasIndex(c => c.DirectKey).IsUnique();
        conversation.Property(c => c.Title).HasMaxLength(ChatLimits.TitleMaxLength);
        // One chat per event; the direct chats have none.
        conversation.HasIndex(c => c.EventId).IsUnique();
        // Expiry job: temporary chats past their time.
        conversation.HasIndex(c => new { c.Status, c.ExpiresAt });

        var participant = modelBuilder.Entity<Participant>();
        participant.ToTable("participants");
        participant.HasKey(p => new { p.ConversationId, p.UserId });
        participant.Property(p => p.UserId).HasMaxLength(ChatLimits.UserIdMaxLength);
        participant.HasOne<Conversation>().WithMany().HasForeignKey(p => p.ConversationId).OnDelete(DeleteBehavior.Cascade);
        participant.HasIndex(p => p.UserId);

        var attached = modelBuilder.Entity<ConversationEvent>();
        attached.ToTable("conversation_events");
        attached.HasKey(e => new { e.ConversationId, e.EventId });
        attached.Property(e => e.SenderUserId).HasMaxLength(ChatLimits.UserIdMaxLength);
        attached.HasOne<Conversation>().WithMany().HasForeignKey(e => e.ConversationId).OnDelete(DeleteBehavior.Cascade);

        var message = modelBuilder.Entity<MlsMessage>();
        message.ToTable("messages");
        message.HasKey(m => m.Seq);
        message.Property(m => m.Seq).UseIdentityAlwaysColumn();
        message.Property(m => m.SenderUserId).HasMaxLength(ChatLimits.UserIdMaxLength);
        message.Property(m => m.Kind).HasConversion<string>().HasMaxLength(16);
        message.HasOne<Conversation>().WithMany().HasForeignKey(m => m.ConversationId).OnDelete(DeleteBehavior.Cascade);
        // A device reads a chat from its last sequence number.
        message.HasIndex(m => new { m.ConversationId, m.Seq });

        var welcome = modelBuilder.Entity<PendingWelcome>();
        welcome.ToTable("welcomes");
        welcome.HasKey(w => w.Id);
        welcome.HasOne<Conversation>().WithMany().HasForeignKey(w => w.ConversationId).OnDelete(DeleteBehavior.Cascade);
        welcome.HasOne<Device>().WithMany().HasForeignKey(w => w.DeviceId).OnDelete(DeleteBehavior.Cascade);
        welcome.HasIndex(w => w.DeviceId);

        var preferences = modelBuilder.Entity<ChatPreferences>();
        preferences.ToTable("preferences");
        preferences.HasKey(p => p.UserId);
        preferences.Property(p => p.UserId).HasMaxLength(ChatLimits.UserIdMaxLength);

        var file = modelBuilder.Entity<ChatFile>();
        file.ToTable("files");
        file.HasKey(f => f.Id);
        file.Property(f => f.UploaderId).HasMaxLength(ChatLimits.UserIdMaxLength);
        file.Property(f => f.StorageKey).HasMaxLength(ChatLimits.StorageKeyMaxLength);
        file.HasOne<Conversation>().WithMany().HasForeignKey(f => f.ConversationId).OnDelete(DeleteBehavior.Cascade);
        file.HasIndex(f => f.ConversationId);
    }
}
