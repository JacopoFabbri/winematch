namespace WineMatch.ServiceDefaults.Models;

/// <summary>A message already handled by a queue: <see cref="Key"/> is <c>&lt;queue&gt;:&lt;message id&gt;</c>.</summary>
public sealed record ProcessedMessage
{
    public const int KeyMaxLength = 200;

    public required string Key { get; init; }

    public required DateTimeOffset ProcessedAt { get; init; }

    public static ProcessedMessage Create(string queueName, string messageId, DateTimeOffset now)
    {
        return new() { Key = KeyOf(queueName, messageId), ProcessedAt = now };
    }

    public static string KeyOf(string queueName, string messageId)
    {
        return queueName + ":" + messageId;
    }
}
