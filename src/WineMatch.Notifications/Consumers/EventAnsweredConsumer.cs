using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells the organizer who is coming: "Going" and "Maybe" notify, another answer or none retracts.</summary>
public sealed class EventAnsweredConsumer : MessageConsumer<EventAnswered>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.event-answered";
        }
    }

    public EventAnsweredConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<EventAnsweredConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(EventAnswered message, IServiceProvider services, CancellationToken ct)
    {
        var notify = services.GetRequiredService<INotifyService>();
        var request = NotifyRequest.EventAnswered(message.OrganizerId, message.UserId, message.EventId);
        return message.Answer is "Going" or "Maybe" ? notify.NotifyAsync(request, ct) : notify.RetractAsync(request, ct);
    }
}
