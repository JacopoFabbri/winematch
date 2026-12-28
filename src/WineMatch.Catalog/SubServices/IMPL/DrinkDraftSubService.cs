using WineMatch.Catalog.Models;
using WineMatch.Catalog.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class DrinkDraftSubService : IDrinkDraftSubService
{
    private const int NameMinLength = 2;
    private const decimal MaxAbv = 100m;

    public DrinkDraft Validate(ProposeDrinkRequest request)
    {
        var problems = new List<FieldProblem>();
        var name = Clean(request.Name);
        if (name is null)
        {
            problems.Add(FieldProblem.Create("name", FieldErrorCodes.Required));
        }
        else if (name.Length < NameMinLength)
        {
            problems.Add(FieldProblem.Create("name", FieldErrorCodes.TooShort));
        }

        CheckLength(problems, "name", name, Drink.NameMaxLength);
        var producer = Clean(request.Producer);
        CheckLength(problems, "producer", producer, Drink.ProducerMaxLength);
        var style = Clean(request.Style);
        CheckLength(problems, "style", style, Drink.StyleMaxLength);
        var region = Clean(request.Region);
        CheckLength(problems, "region", region, Drink.RegionMaxLength);
        var country = Clean(request.Country)?.ToUpperInvariant();
        if (country is not null && !IsCountryCode(country))
        {
            problems.Add(FieldProblem.Create("country", FieldErrorCodes.InvalidFormat));
        }

        if (request.Abv is { } abv && (abv < 0 || abv > MaxAbv))
        {
            problems.Add(FieldProblem.Create("abv", FieldErrorCodes.OutOfRange));
        }

        if (!Enum.IsDefined(request.Category))
        {
            problems.Add(FieldProblem.Create("category", FieldErrorCodes.InvalidFormat));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The proposed drink has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        return new DrinkDraft(request.Category, name!, producer, style, country, region, request.Abv);
    }

    private static string? Clean(string? value)
    {
        var trimmed = value?.Trim();
        return string.IsNullOrEmpty(trimmed) ? null : trimmed;
    }

    private static void CheckLength(List<FieldProblem> problems, string key, string? value, int max)
    {
        if (value is not null && value.Length > max)
        {
            problems.Add(FieldProblem.Create(key, FieldErrorCodes.TooLong));
        }
    }

    private static bool IsCountryCode(string value)
    {
        return value.Length == Drink.CountryLength && char.IsAsciiLetterUpper(value[0]) && char.IsAsciiLetterUpper(value[1]);
    }
}
