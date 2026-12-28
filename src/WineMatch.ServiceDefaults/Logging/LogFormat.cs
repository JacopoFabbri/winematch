namespace WineMatch.ServiceDefaults.Logging;

/// <summary>How the console lines are written.</summary>
public enum LogFormat
{
    /// <summary>Readable lines, for development.</summary>
    Text,

    /// <summary>One ECS JSON object per line, for the log store of the cluster.</summary>
    Json,
}
