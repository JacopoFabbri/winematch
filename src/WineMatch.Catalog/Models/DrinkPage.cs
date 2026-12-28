namespace WineMatch.Catalog.Models;

public sealed record DrinkPage(IReadOnlyList<DrinkView> Items, int Page, int PageSize, int Total)
{
    public static DrinkPage Create(IReadOnlyList<DrinkView> items, PageRequest page, int total)
    {
        return new(items, page.Page, page.PageSize, total);
    }
}
