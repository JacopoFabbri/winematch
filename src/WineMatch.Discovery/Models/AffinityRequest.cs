namespace WineMatch.Discovery.Models;

/// <summary>The users to compare with the viewer (at most <see cref="MaxUsers"/>).</summary>
public sealed record AffinityRequest(IReadOnlyList<string>? UserIds)
{
    public const int MaxUsers = 100;
}
