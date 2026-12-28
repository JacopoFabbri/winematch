using System.Net.Mail;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.Notifications.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed class PreferenceSubService : IPreferenceSubService
{
    private readonly IPreferenceRepository _preferences;

    public PreferenceSubService(IPreferenceRepository preferences)
    {
        _preferences = preferences;
    }

    public async Task<IReadOnlyList<TypePreference>> ListAsync(string userId, CancellationToken ct)
    {
        var saved = await _preferences.ListAsync(userId, ct);
        var result = new List<TypePreference>();
        foreach (var type in Enum.GetValues<NotificationType>())
        {
            var row = saved.FirstOrDefault(p => p.Type == type);
            result.Add(row?.ToPreference() ?? TypePreference.DefaultFor(type));
        }

        return result;
    }

    public async Task<TypePreference> GetAsync(string userId, NotificationType type, CancellationToken ct)
    {
        var all = await ListAsync(userId, ct);
        return all.First(p => p.Type == type.ToString());
    }

    public async Task<NotificationSettings> GetSettingsAsync(string userId, CancellationToken ct)
    {
        return await _preferences.GetSettingsAsync(userId, ct) ?? NotificationSettings.DefaultFor(userId);
    }

    public async Task SaveAsync(string userId, SavePreferencesRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var problems = Validate(request);
        if (problems.Count > 0)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The notification preferences have invalid fields.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = problems });
        }

        var current = await ListAsync(userId, ct);
        var rows = new List<NotificationPreference>();
        foreach (var preference in current)
        {
            var chosen = request.Items?.LastOrDefault(i => i.Type == preference.Type) ?? preference;
            rows.Add(NotificationPreference.Create(userId, Enum.Parse<NotificationType>(preference.Type), chosen));
        }

        var settings = NotificationSettings.Create(userId, request.Language ?? NotificationLimits.DefaultLanguage, request.Email, now);
        await _preferences.SaveAsync(settings, rows, ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _preferences.DeleteUserAsync(userId, ct);
    }

    internal static List<FieldProblem> Validate(SavePreferencesRequest request)
    {
        List<FieldProblem> problems = [];
        if (request.Language is not null && !NotificationLimits.Languages.Contains(request.Language, StringComparer.Ordinal))
        {
            problems.Add(FieldProblem.Create("language", FieldErrorCodes.InvalidFormat));
        }

        if (request.Email is not null && (request.Email.Length > NotificationLimits.EmailMaxLength || !MailAddress.TryCreate(request.Email, out _)))
        {
            problems.Add(FieldProblem.Create("email", FieldErrorCodes.InvalidFormat));
        }

        foreach (var item in request.Items ?? [])
        {
            if (!Enum.TryParse<NotificationType>(item.Type, ignoreCase: false, out var type) || !Enum.IsDefined(type))
            {
                problems.Add(FieldProblem.Create("items", FieldErrorCodes.InvalidFormat));
                break;
            }
        }

        return problems;
    }
}
