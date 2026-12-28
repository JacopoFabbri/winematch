using System.ComponentModel.DataAnnotations;

namespace WineMatch.ServiceDefaults.Options;

/// <summary>RabbitMQ topology and retry policy, the same for every service.</summary>
public sealed class MessagingOptions
{
    public const string SectionName = "Messaging";

    /// <summary>The topic exchange shared by the services; the routing key is the message type name.</summary>
    [Required]
    public string ExchangeName { get; set; } = "winematch";

    /// <summary>Attempts before a message goes to the dead-letter queue (the first one included).</summary>
    [Range(1, 20)]
    public int MaxAttempts { get; set; } = 5;

    /// <summary>Wait in the retry queue before the next attempt.</summary>
    [Range(typeof(TimeSpan), "00:00:01", "01:00:00")]
    public TimeSpan RetryDelay { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>How long the id of a handled message is kept to skip a redelivery.</summary>
    [Range(typeof(TimeSpan), "01:00:00", "30.00:00:00")]
    public TimeSpan ProcessedMessageRetention { get; set; } = TimeSpan.FromDays(7);
}
