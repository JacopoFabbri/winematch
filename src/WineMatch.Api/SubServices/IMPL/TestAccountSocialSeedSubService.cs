using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Seed;
using WineMatch.Api.Models.Social;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Images.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class TestAccountSocialSeedSubService : ITestAccountSocialSeedSubService
{
    private const int PhotoSide = 1200;
    private const int PostWidth = 1200;
    private const int PostHeight = 900;
    private const int HueStep = 60;

    private readonly IProfilesClient _profiles;
    private readonly ISocialClient _social;
    private readonly IPhotoSubService _photos;
    private readonly IPlaceholderImageGenerator _placeholders;

    public TestAccountSocialSeedSubService(IProfilesClient profiles, ISocialClient social, IPhotoSubService photos, IPlaceholderImageGenerator placeholders)
    {
        _profiles = profiles;
        _social = social;
        _photos = photos;
        _placeholders = placeholders;
    }

    public async Task<SocialSeedResult> SeedAsync(string provaUserId, string prova2UserId, CancellationToken ct)
    {
        var photos = await SeedPhotosAsync(provaUserId, SeedAccount.Prova, ct) + await SeedPhotosAsync(prova2UserId, SeedAccount.Prova2, ct);
        var posts = await SeedPostsAsync(provaUserId, prova2UserId, SeedAccount.Prova, ct) + await SeedPostsAsync(prova2UserId, provaUserId, SeedAccount.Prova2, ct);
        return new SocialSeedResult(photos, posts);
    }

    private async Task<int> SeedPhotosAsync(string userId, SeedAccount account, CancellationToken ct)
    {
        var existing = new HashSet<Guid>();
        foreach (var photo in await _profiles.ListPhotosAsync(userId, ct))
        {
            existing.Add(photo.Id);
        }

        var added = 0;
        for (var i = 0; i < account.PhotoIds.Count; i++)
        {
            var id = account.PhotoIds[i];
            if (existing.Contains(id))
            {
                continue;
            }

            var stored = await _photos.StoreProfilePhotoAsync(id, _placeholders.CreatePng(PhotoSide, PhotoSide, account.Hue + (i * HueStep)), ct);
            await _profiles.AddPhotoAsync(userId, new AddProfilePhotoDto(id, stored.Width, stored.Height), ct);
            added++;
        }

        return added;
    }

    private async Task<int> SeedPostsAsync(string userId, string otherUserId, SeedAccount account, CancellationToken ct)
    {
        var added = 0;
        foreach (var post in account.Posts)
        {
            if (await ExistsAsync(post.Id, userId, ct))
            {
                continue;
            }

            var card = await _profiles.ListCardAsync(userId, post.Category, 1, 1, ct);
            if (card.Items.Count == 0)
            {
                continue;
            }

            var stored = await _photos.StorePostPhotoAsync(post.Id, _placeholders.CreatePng(PostWidth, PostHeight, post.Hue), ct);
            IReadOnlyList<string> tags = post.TagsTheOther ? [otherUserId] : [];
            var request = new CreatePostDto(post.Id, card.Items[0].DrinkId, null, post.Score, post.Text, null, tags, stored.Width, stored.Height);
            await _social.CreatePostAsync(userId, request, ct);
            added++;
        }

        return added;
    }

    private async Task<bool> ExistsAsync(Guid postId, string userId, CancellationToken ct)
    {
        try
        {
            await _social.GetPostAsync(postId, userId, ct);
            return true;
        }
        catch (WineMatchException ex) when (ex.Code == ErrorCodes.PostNotFound)
        {
            return false;
        }
    }
}
