using System.Text.Json;
using System.Text.Json.Serialization;

namespace WineMatch.ServiceDefaults.Messaging;

/// <summary>Wire format of the messages: web JSON with enums as strings, identical for publishers and consumers.</summary>
internal static class MessageJson
{
    public const string ContentType = "application/json";

    public static JsonSerializerOptions Options { get; } = CreateOptions();

    /// <summary>The routing key is the type name: renaming a message type is a breaking change.</summary>
    public static string RoutingKeyOf<T>()
    {
        return typeof(T).Name;
    }

    private static JsonSerializerOptions CreateOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
