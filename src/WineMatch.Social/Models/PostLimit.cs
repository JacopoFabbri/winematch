namespace WineMatch.Social.Models;

/// <summary>How many posts a page of the feed or of a profile holds.</summary>
public sealed record PostLimit
{
    public const int Default = 10;
    public const int Max = 30;

    public static int Clamp(int? limit)
    {
        return Math.Clamp(limit ?? Default, 1, Max);
    }
}
