namespace WineMatch.Api.Models.Seed;

/// <summary>The fixed ids of a test account's photos and posts: the seed adds only what is missing.</summary>
public sealed record SeedAccount(IReadOnlyList<Guid> PhotoIds, int Hue, IReadOnlyList<SeedPost> Posts)
{
    public static SeedAccount Prova { get; } = new(
        [new Guid("5e1f0c2a-0001-4b1e-9c1a-7f1e2b3c4d01"), new Guid("5e1f0c2a-0002-4b1e-9c1a-7f1e2b3c4d01")],
        340,
        [
            new SeedPost(new Guid("5e1f0c2a-1001-4b1e-9c1a-7f1e2b3c4d01"), ServiceDefaults.Models.DrinkCategory.Wine, 92, "Serata perfetta: questo rosso si apre piano e non finisce più.", true, 350),
            new SeedPost(new Guid("5e1f0c2a-1002-4b1e-9c1a-7f1e2b3c4d01"), ServiceDefaults.Models.DrinkCategory.Amaro, 85, "Dopo cena, un dito e basta.", false, 25),
        ]);

    public static SeedAccount Prova2 { get; } = new(
        [new Guid("5e1f0c2a-0001-4b1e-9c1a-7f1e2b3c4d02"), new Guid("5e1f0c2a-0002-4b1e-9c1a-7f1e2b3c4d02")],
        200,
        [
            new SeedPost(new Guid("5e1f0c2a-1001-4b1e-9c1a-7f1e2b3c4d02"), ServiceDefaults.Models.DrinkCategory.Beer, 88, "Fresca, amara il giusto: da rifare.", true, 45),
        ]);
}
