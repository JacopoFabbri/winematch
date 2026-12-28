using System.Collections.Concurrent;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.ServiceDefaults.Messaging.IMPL;

/// <summary>
/// Deduplication in memory, for a service without a database whose handlers are harmless when repeated (realtime
/// fan-out, idempotent deletes). Bounded: the oldest ids are forgotten first.
/// </summary>
public sealed class MemoryProcessedMessageStore : IProcessedMessageStore
{
    internal const int Capacity = 10000;

    private readonly ConcurrentDictionary<string, byte> _ids = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<string> _order = new();

    public Task<bool> ExistsAsync(string queueName, string messageId, CancellationToken ct)
    {
        return Task.FromResult(_ids.ContainsKey(KeyOf(queueName, messageId)));
    }

    public Task MarkAsync(string queueName, string messageId, DateTimeOffset now, CancellationToken ct)
    {
        var key = KeyOf(queueName, messageId);
        if (_ids.TryAdd(key, 0))
        {
            _order.Enqueue(key);
        }

        while (_order.Count > Capacity && _order.TryDequeue(out var oldest))
        {
            _ids.TryRemove(oldest, out _);
        }

        return Task.CompletedTask;
    }

    private static string KeyOf(string queueName, string messageId)
    {
        return queueName + "/" + messageId;
    }
}
