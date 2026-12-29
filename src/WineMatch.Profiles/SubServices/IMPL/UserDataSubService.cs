using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class UserDataSubService : IUserDataSubService
{
    private readonly IProfileRepository _profiles;
    private readonly ITasteCardRepository _card;
    private readonly IFollowRepository _follows;
    private readonly IProfilePhotoRepository _photos;
    private readonly IBlockRepository _blocks;
    private readonly IReportRepository _reports;
    private readonly IAgeDeclarationRepository _declarations;
    private readonly ISuspensionRepository _suspensions;

    public UserDataSubService(IProfileRepository profiles, ITasteCardRepository card, IFollowRepository follows, IProfilePhotoRepository photos, IBlockRepository blocks, IReportRepository reports, IAgeDeclarationRepository declarations, ISuspensionRepository suspensions)
    {
        _blocks = blocks;
        _declarations = declarations;
        _suspensions = suspensions;
        _reports = reports;
        _profiles = profiles;
        _card = card;
        _follows = follows;
        _photos = photos;
    }

    public async Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct)
    {
        var (entries, vintages) = await _card.DeleteUserDataAsync(userId, ct);
        var follows = await _follows.DeleteUserAsync(userId, ct);
        var blocks = await _blocks.DeleteUserAsync(userId, ct);
        var reports = await _reports.DeleteUserAsync(userId, ct);
        // Only the metadata: the gateway deletes the image files with the account (see ERRORI_UI / PIANO, phase 8).
        var photos = await _photos.DeleteUserAsync(userId, ct);
        var profiles = await _profiles.DeleteAsync(userId, ct);
        var declarations = await _declarations.DeleteUserAsync(userId, ct);
        var suspensions = await _suspensions.DeleteUserAsync(userId, ct);
        return new UserDataDeletion(profiles, entries, vintages, follows, photos, blocks, reports, declarations, suspensions);
    }
}
