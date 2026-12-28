namespace WineMatch.Notifications.Models;

public sealed record PageRequest(int Page, int PageSize)
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 50;

    public int Skip
    {
        get
        {
            return (Page - 1) * PageSize;
        }
    }

    public static PageRequest Create(int? page, int? pageSize)
    {
        return new PageRequest(Math.Max(1, page ?? 1), Math.Clamp(pageSize ?? DefaultPageSize, 1, MaxPageSize));
    }
}
