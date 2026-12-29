namespace WineMatch.Api.Models.Seed;

/// <summary>
/// A sample event of a test account, in the organizer's profile city. The start is fixed at the first seed
/// (<see cref="DaysAhead"/> days later), so the event ages like a real one: an open point of the plan.
/// </summary>
public sealed record SeedEvent(
    Guid Id,
    Guid PhotoId,
    string Title,
    string Description,
    bool IsPublic,
    int DaysAhead,
    int Hours,
    bool Answers,
    bool GuestListVisible,
    bool GuestsCanInvite,
    bool InvitesTheOther,
    int Hue)
{
    public static IReadOnlyList<SeedEvent> Prova { get; } =
    [
        new SeedEvent(
            new Guid("5e1f0c2a-2001-4b1e-9c1a-7f1e2b3c4d01"),
            new Guid("5e1f0c2a-2101-4b1e-9c1a-7f1e2b3c4d01"),
            "Degustazione di rossi in enoteca",
            "Sei rossi italiani alla cieca, poi si vota il preferito. Porta la tua curiosità.",
            true,
            14,
            3,
            true,
            true,
            false,
            true,
            10),
    ];

    public static IReadOnlyList<SeedEvent> Prova2 { get; } =
    [
        new SeedEvent(
            new Guid("5e1f0c2a-2001-4b1e-9c1a-7f1e2b3c4d02"),
            new Guid("5e1f0c2a-2101-4b1e-9c1a-7f1e2b3c4d02"),
            "Birre artigianali in terrazza",
            "Una serata tra amici con le birre di tre birrifici della zona. Solo su invito.",
            false,
            21,
            4,
            true,
            false,
            true,
            true,
            50),
    ];
}
