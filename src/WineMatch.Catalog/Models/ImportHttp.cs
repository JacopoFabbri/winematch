namespace WineMatch.Catalog.Models;

/// <summary>HTTP settings shared by the clients of the open sources.</summary>
public static class ImportHttp
{
    /// <summary>A SPARQL query over all the wines of Wikidata takes tens of seconds.</summary>
    public static TimeSpan Timeout { get; } = TimeSpan.FromSeconds(90);
}
