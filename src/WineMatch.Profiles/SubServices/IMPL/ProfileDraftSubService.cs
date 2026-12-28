using WineMatch.Profiles.Models;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class ProfileDraftSubService : IProfileDraftSubService
{
    private const double MaxLatitude = 90;
    private const double MaxLongitude = 180;

    public ProfileDraft Validate(SaveProfileRequest request, DateOnly today)
    {
        var problems = new List<FieldProblem>();
        var name = Clean(request.DisplayName);
        if (name is null)
        {
            problems.Add(FieldProblem.Create("displayName", FieldErrorCodes.Required));
        }
        else if (name.Length < Profile.DisplayNameMinLength)
        {
            problems.Add(FieldProblem.Create("displayName", FieldErrorCodes.TooShort));
        }
        else if (name.Length > Profile.DisplayNameMaxLength)
        {
            problems.Add(FieldProblem.Create("displayName", FieldErrorCodes.TooLong));
        }

        CheckBirthDate(problems, request.BirthDate, today);
        var city = CheckCity(problems, request.City);
        var bio = Clean(request.Bio);
        if (bio is not null && bio.Length > Profile.BioMaxLength)
        {
            problems.Add(FieldProblem.Create("bio", FieldErrorCodes.TooLong));
        }

        if (request.Gender is { } gender && !Enum.IsDefined(gender))
        {
            problems.Add(FieldProblem.Create("gender", FieldErrorCodes.InvalidFormat));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The profile has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        return new ProfileDraft(name!, request.BirthDate!.Value, request.Gender, city!, bio);
    }

    private static void CheckBirthDate(List<FieldProblem> problems, DateOnly? birthDate, DateOnly today)
    {
        if (birthDate is not { } value)
        {
            problems.Add(FieldProblem.Create("birthDate", FieldErrorCodes.Required));
            return;
        }

        var age = new BirthDate(value).AgeOn(today);
        if (age < Profile.MinAge || age > Profile.MaxAge)
        {
            problems.Add(FieldProblem.Create("birthDate", FieldErrorCodes.OutOfRange));
        }
    }

    private static City? CheckCity(List<FieldProblem> problems, City? city)
    {
        if (city is null)
        {
            problems.Add(FieldProblem.Create("city", FieldErrorCodes.Required));
            return null;
        }

        var osmId = Clean(city.OsmId);
        var name = Clean(city.Name);
        var region = Clean(city.Region);
        var country = Clean(city.CountryCode)?.ToUpperInvariant();
        var valid = osmId is not null && osmId.Length <= Profile.OsmIdMaxLength
            && name is not null && name.Length <= Profile.CityNameMaxLength
            && (region is null || region.Length <= Profile.CityNameMaxLength)
            && country is not null && IsCountryCode(country)
            && Math.Abs(city.Latitude) <= MaxLatitude && Math.Abs(city.Longitude) <= MaxLongitude;
        if (!valid)
        {
            problems.Add(FieldProblem.Create("city", FieldErrorCodes.InvalidFormat));
            return null;
        }

        return new City(osmId!, name!, region, country!, city.Latitude, city.Longitude);
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static bool IsCountryCode(string value)
    {
        return value.Length == Profile.CountryCodeLength && char.IsAsciiLetterUpper(value[0]) && char.IsAsciiLetterUpper(value[1]);
    }
}
