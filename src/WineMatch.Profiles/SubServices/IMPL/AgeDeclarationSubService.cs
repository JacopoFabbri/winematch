using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class AgeDeclarationSubService : IAgeDeclarationSubService
{
    private readonly IAgeDeclarationRepository _declarations;

    public AgeDeclarationSubService(IAgeDeclarationRepository declarations)
    {
        _declarations = declarations;
    }

    public async Task<AgeDeclaration> DeclareAsync(string userId, DeclareAgeRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var problems = new List<FieldProblem>();
        if (request.BirthDate is not { } birthDate)
        {
            problems.Add(FieldProblem.Create("birthDate", FieldErrorCodes.Required));
        }
        else if (!IsAllowedAge(new BirthDate(birthDate).AgeOn(DateOnly.FromDateTime(now.UtcDateTime))))
        {
            problems.Add(FieldProblem.Create("birthDate", FieldErrorCodes.OutOfRange));
        }

        if (!request.Adult)
        {
            problems.Add(FieldProblem.Create("adult", FieldErrorCodes.Required));
        }

        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The age declaration has invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var declaration = AgeDeclaration.Create(userId, request.BirthDate!.Value, now);
        await _declarations.SaveAsync(declaration, ct);
        return declaration;
    }

    public async Task<AgeDeclaration> GetAsync(string userId, CancellationToken ct)
    {
        var declaration = await _declarations.GetAsync(userId, ct);
        if (declaration is null)
        {
            throw new WineMatchException(ErrorCodes.AgeDeclarationNotFound, $"User {userId} has no age declaration.", StatusCodes.Status404NotFound);
        }

        return declaration;
    }

    /// <summary>The same range as the profile's birth date: a future date gives a negative age.</summary>
    private static bool IsAllowedAge(int age)
    {
        return age >= Profile.MinAge && age <= Profile.MaxAge;
    }
}
