using WineMatch.Profiles.Models;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class TasteScoreSubService : ITasteScoreSubService
{
    public TasteScore Validate(int score, string? note)
    {
        var problems = new List<FieldProblem>();
        if (score < TasteEntry.MinScore || score > TasteEntry.MaxScore)
        {
            problems.Add(FieldProblem.Create("score", FieldErrorCodes.OutOfRange));
        }

        var trimmed = note?.Trim();
        var clean = string.IsNullOrEmpty(trimmed) ? null : trimmed;
        if (clean is not null && clean.Length > TasteEntry.NoteMaxLength)
        {
            problems.Add(FieldProblem.Create("note", FieldErrorCodes.TooLong));
        }

        ThrowIfAny(problems, "The score or the note is invalid.");
        return new TasteScore(score, clean);
    }

    public void ValidateYear(int year, DateOnly today)
    {
        if (year < Vintage.MinYear || year > today.Year)
        {
            ThrowIfAny([FieldProblem.Create("year", FieldErrorCodes.OutOfRange)], $"Vintage {year} is out of range.");
        }
    }

    private static void ThrowIfAny(List<FieldProblem> problems, string message)
    {
        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                message,
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }
    }
}
