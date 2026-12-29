using System.Collections.Concurrent;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Events.Tests.Fakes;

public sealed class RecordingMessagePublisher : IMessagePublisher
{
    public ConcurrentQueue<object> Messages { get; } = new();

    public Task PublishAsync<T>(T message, string correlationId, CancellationToken ct) where T : class
    {
        Messages.Enqueue(message);
        return Task.CompletedTask;
    }

    public IReadOnlyList<T> OfType<T>()
    {
        return Messages.OfType<T>().ToList();
    }
}
