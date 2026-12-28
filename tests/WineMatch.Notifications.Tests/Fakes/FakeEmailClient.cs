using System.Collections.Concurrent;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Tests.Fakes;

public sealed class FakeEmailClient : IEmailClient
{
    public ConcurrentQueue<EmailMessage> Sent { get; } = new();

    public bool IsConfigured { get; set; } = true;

    public Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        Sent.Enqueue(message);
        return Task.CompletedTask;
    }
}
