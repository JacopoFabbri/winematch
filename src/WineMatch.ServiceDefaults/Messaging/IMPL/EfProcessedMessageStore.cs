using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Models;
using WineMatch.ServiceDefaults.Options;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.ServiceDefaults.Messaging.IMPL;

/// <summary>
/// Processed message ids in the <c>processed_messages</c> table of the service schema (the context maps it with
/// <see cref="ProcessedMessageModelExtensions.MapProcessedMessages"/>). Marking also deletes the ids older than
/// the retention: no job is needed.
/// </summary>
public sealed class EfProcessedMessageStore<TContext> : IProcessedMessageStore where TContext : DbContext
{
    private readonly TContext _db;
    private readonly IOptions<MessagingOptions> _options;

    public EfProcessedMessageStore(TContext db, IOptions<MessagingOptions> options)
    {
        _db = db;
        _options = options;
    }

    public Task<bool> ExistsAsync(string queueName, string messageId, CancellationToken ct)
    {
        var key = ProcessedMessage.KeyOf(queueName, messageId);
        return _db.Set<ProcessedMessage>().AsNoTracking().AnyAsync(m => m.Key == key, ct);
    }

    public async Task MarkAsync(string queueName, string messageId, DateTimeOffset now, CancellationToken ct)
    {
        await _db.TryInsertAsync(ProcessedMessage.Create(queueName, messageId, now), ct);
        var expired = now - _options.Value.ProcessedMessageRetention;
        await _db.Set<ProcessedMessage>().Where(m => m.ProcessedAt < expired).ExecuteDeleteAsync(ct);
    }
}
