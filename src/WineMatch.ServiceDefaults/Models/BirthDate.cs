namespace WineMatch.ServiceDefaults.Models;

/// <summary>
/// A birth date and the age it gives on a day: Profiles checks 18+ with it, the gateway shows only the age. Born on
/// 29 February, the birthday of a common year is 28 February (<see cref="DateOnly.AddYears"/>).
/// </summary>
public sealed record BirthDate(DateOnly Value)
{
    public int AgeOn(DateOnly today)
    {
        var age = today.Year - Value.Year;
        if (today < Value.AddYears(age))
        {
            age--;
        }

        return age;
    }
}
