namespace WineMatch.Api.SubServices.INT;

/// <summary>The display names of users, for the lists that show who wrote or acted.</summary>
public interface IDisplayNameSubService
{
    /// <summary>Users without a profile are left out.</summary>
    Task<IReadOnlyDictionary<string, string>> GetAsync(IReadOnlyCollection<string> userIds, CancellationToken ct);
}
