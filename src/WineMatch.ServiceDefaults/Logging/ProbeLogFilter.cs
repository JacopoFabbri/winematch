using Microsoft.AspNetCore.Http;
using NLog;
using NLog.Filters;

namespace WineMatch.ServiceDefaults.Logging;

/// <summary>
/// Drops every event written while serving a health probe (<c>/health</c>, <c>/alive</c>), whatever its logger:
/// the readiness probe runs every few seconds and its database check would fill the logs with <c>SELECT 1</c>.
/// </summary>
internal sealed class ProbeLogFilter
{
    private readonly IHttpContextAccessor _http;

    public ProbeLogFilter(IHttpContextAccessor http)
    {
        _http = http;
    }

    public FilterResult Check(LogEventInfo logEvent)
    {
        var context = _http.HttpContext;
        return context is not null && ServiceDefaultsExtensions.IsHealthRequest(context)
            ? FilterResult.IgnoreFinal
            : FilterResult.Neutral;
    }
}
