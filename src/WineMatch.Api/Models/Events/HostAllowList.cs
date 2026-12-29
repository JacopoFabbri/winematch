namespace WineMatch.Api.Models.Events;

/// <summary>An https URL whose host is one of <see cref="Hosts"/> or a subdomain of one.</summary>
public sealed record HostAllowList(IReadOnlyList<string> Hosts)
{
    public bool Allows(Uri uri)
    {
        if (!uri.IsAbsoluteUri || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort)
        {
            return false;
        }

        var host = uri.IdnHost.TrimEnd('.');
        foreach (var allowed in Hosts)
        {
            if (string.Equals(host, allowed, StringComparison.OrdinalIgnoreCase) || host.EndsWith("." + allowed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
