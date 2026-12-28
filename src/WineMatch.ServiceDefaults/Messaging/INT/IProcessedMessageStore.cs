namespace WineMatch.ServiceDefaults.Messaging.INT;

/// <summary>Remembers the messages already handled by a queue, so a redelivered message is not handled twice.</summary>
public interface IProcessedMessageStore
{
    Task<bool> ExistsAsync(string queueName, string messageId, CancellationToken ct);

    Task MarkAsync(string queueName, string messageId, DateTimeOffset now, CancellationToken ct);
}
