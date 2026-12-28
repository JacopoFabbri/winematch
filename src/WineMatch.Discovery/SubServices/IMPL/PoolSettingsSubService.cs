using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class PoolSettingsSubService : IPoolSettingsSubService
{
    /// <summary>The names of the gender enum of Profiles.</summary>
    internal static readonly string[] KnownGenders = ["Man", "Woman", "NonBinary"];

    private readonly IPoolStateRepository _state;

    public PoolSettingsSubService(IPoolStateRepository state)
    {
        _state = state;
    }

    public async Task<PoolSettings> GetEffectiveAsync(Candidate viewer, DateOnly today, CancellationToken ct)
    {
        return await _state.GetSettingsAsync(viewer.UserId, ct) ?? PoolSettings.DefaultFor(viewer, today);
    }

    public async Task<PoolSettings> SaveAsync(string userId, SavePoolSettingsRequest request, DateTimeOffset now, CancellationToken ct)
    {
        Validate(request);
        var settings = PoolSettings.Create(userId, request, now);
        await _state.SaveSettingsAsync(settings, ct);
        return settings;
    }

    internal static void Validate(SavePoolSettingsRequest request)
    {
        List<FieldProblem> problems = [];
        if (request.CountryCode is { } country && !IsCountryCode(country))
        {
            problems.Add(FieldProblem.Create("countryCode", FieldErrorCodes.InvalidFormat));
        }

        if (request.CityOsmId is { Length: 0 or > Candidate.OsmIdMaxLength })
        {
            problems.Add(FieldProblem.Create("cityOsmId", FieldErrorCodes.InvalidFormat));
        }

        if (request.CityOsmId is not null && string.IsNullOrWhiteSpace(request.CityName))
        {
            problems.Add(FieldProblem.Create("cityName", FieldErrorCodes.Required));
        }

        if (request.CityName is { Length: > PoolSettings.CityNameMaxLength })
        {
            problems.Add(FieldProblem.Create("cityName", FieldErrorCodes.TooLong));
        }

        if (request.MinAge is < PoolSettings.MinAge or > PoolSettings.MaxAge)
        {
            problems.Add(FieldProblem.Create("minAge", FieldErrorCodes.OutOfRange));
        }

        if (request.MaxAge is < PoolSettings.MinAge or > PoolSettings.MaxAge || request.MaxAge < request.MinAge)
        {
            problems.Add(FieldProblem.Create("maxAge", FieldErrorCodes.OutOfRange));
        }

        if (request.SimilarPercent is < 0 or > 100)
        {
            problems.Add(FieldProblem.Create("similarPercent", FieldErrorCodes.OutOfRange));
        }

        foreach (var gender in request.Genders ?? [])
        {
            if (!KnownGenders.Contains(gender, StringComparer.Ordinal))
            {
                problems.Add(FieldProblem.Create("genders", FieldErrorCodes.InvalidFormat));
                break;
            }
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The pool settings have invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }
    }

    private static bool IsCountryCode(string value)
    {
        return value.Length == Candidate.CountryCodeLength && char.IsAsciiLetterUpper(value[0]) && char.IsAsciiLetterUpper(value[1]);
    }
}
