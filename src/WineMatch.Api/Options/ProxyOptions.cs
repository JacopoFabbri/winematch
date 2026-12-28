namespace WineMatch.Api.Options;

/// <summary>
/// Reverse proxies in front of the gateway (Traefik in the cluster). Only requests coming from these networks may set
/// <c>X-Forwarded-For</c> / <c>X-Forwarded-Proto</c>. Empty in development: no proxy, headers ignored.
/// </summary>
public sealed class ProxyOptions
{
    public const string SectionName = "Proxy";

    /// <summary>CIDR networks, e.g. <c>10.42.0.0/16</c> (pod network of the cluster).</summary>
    public IList<string> KnownNetworks { get; } = [];
}
