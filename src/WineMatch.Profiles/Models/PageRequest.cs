namespace WineMatch.Profiles.Models;

/// <summary>A page of a list, 1-based, with the size clamped to what the service allows.</summary>
public sealed record PageRequest(int Page, int PageSize)
{
    public const int MaxPageSize = 50;
    public const int DefaultPageSize = 20;

    public int Skip
    {
        get
        {
            return (Page - 1) * PageSize;
        }
    }

    public static PageRequest Create(int? page, int? pageSize)
    {
        return new(Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize));
    }
}
