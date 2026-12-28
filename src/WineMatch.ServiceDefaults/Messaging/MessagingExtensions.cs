using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WineMatch.ServiceDefaults.Messaging.IMPL;
using WineMatch.ServiceDefaults.Messaging.INT;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.ServiceDefaults.Messaging;

public static class MessagingExtensions
{
    /// <summary>RabbitMQ connection (Aspire resource <see cref="ResourceNames.RabbitMq"/>) and publisher.</summary>
    public static IHostApplicationBuilder AddWineMatchMessaging(this IHostApplicationBuilder builder)
    {
        builder.AddRabbitMQClient(ResourceNames.RabbitMq);

        builder.Services.AddOptions<MessagingOptions>()
            .BindConfiguration(MessagingOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        builder.Services.AddSingleton<IMessagePublisher, RabbitMqMessagePublisher>();
        return builder;
    }

    /// <summary>
    /// The deduplication store of the consumers, in the schema of <typeparamref name="TContext"/> (which maps the
    /// table with <c>MapProcessedMessages</c>). Consumers are registered by the service with <c>AddHostedService</c>.
    /// </summary>
    public static IHostApplicationBuilder AddProcessedMessageStore<TContext>(this IHostApplicationBuilder builder)
        where TContext : DbContext
    {
        builder.Services.AddScoped<IProcessedMessageStore, EfProcessedMessageStore<TContext>>();
        return builder;
    }

    /// <summary>Deduplication in memory, for a service without a database whose handlers are harmless when repeated.</summary>
    public static IHostApplicationBuilder AddMemoryProcessedMessageStore(this IHostApplicationBuilder builder)
    {
        builder.Services.AddSingleton<IProcessedMessageStore, MemoryProcessedMessageStore>();
        return builder;
    }
}
