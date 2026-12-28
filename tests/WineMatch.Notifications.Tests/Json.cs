using System.Text.Json;
using System.Text.Json.Serialization;

namespace WineMatch.Notifications.Tests;

/// <summary>The JSON the gateway's client reads: web defaults plus enums as strings.</summary>
internal static class Json
{
    public static JsonSerializerOptions Options { get; } = Create();

    private static JsonSerializerOptions Create()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
