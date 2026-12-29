namespace WineMatch.Profiles.Models;

/// <summary>A user found by name. The city tells apart two people with the same name.</summary>
public sealed record ProfileMatch(string UserId, string DisplayName, string CityName)
{
    public static ProfileMatch From(Profile profile)
    {
        return new ProfileMatch(profile.UserId, profile.DisplayName, profile.CityName);
    }
}
