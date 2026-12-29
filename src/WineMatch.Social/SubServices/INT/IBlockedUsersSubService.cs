namespace WineMatch.Social.SubServices.INT;

public interface IBlockedUsersSubService
{
    /// <summary>The users the viewer blocked and those who blocked the viewer: their comments and tags are hidden.</summary>
    Task<IReadOnlyList<string>> ListAsync(string viewerId, CancellationToken ct);
}
