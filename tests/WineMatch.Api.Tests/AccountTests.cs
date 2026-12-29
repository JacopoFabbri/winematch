using System.Net;
using System.Text;
using System.Text.Json;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Tests;

public sealed class AccountTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string NoAppRole = "offline_access";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task Delete_ErasesEveryService_TheFiles_AndTheAccount_ThenSignsOut()
    {
        var user = NewUser();
        factory.Profiles.AddProfile(NewProfile(user));
        var photo = await factory.Profiles.AddPhotoAsync(user, new AddProfilePhotoDto(Guid.NewGuid(), 10, 10), Ct);
        var postId = Guid.NewGuid();
        var eventPhoto = new DeletedEventPhotoDto(Guid.NewGuid(), Guid.NewGuid());
        factory.Social.DeletedPostIds.Add(postId);
        factory.Events.DeletedPhotos.Add(eventPhoto);
        string[] keys =
        [
            PhotoLimits.ProfileKey(photo.Id, PhotoLimits.Full),
            PhotoLimits.ProfileKey(photo.Id, PhotoLimits.Thumb),
            PhotoLimits.PostKey(postId),
            PhotoLimits.EventKey(eventPhoto.EventId, eventPhoto.PhotoId),
        ];
        foreach (var key in keys)
        {
            factory.Files.Files[key] = ([1], "image/webp");
        }

        // An account without the app role can still erase itself: the right to erasure does not wait for the age check.
        var response = await SendAsync(factory.SessionCookie(user, NoAppRole), new DeleteAccountV1Request(true));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Contains(user, factory.Profiles.DeletedUsers);
        Assert.Contains(user, factory.Social.DeletedUsers);
        Assert.Contains(user, factory.Events.DeletedUsers);
        Assert.Contains(user, factory.Chat.DeletedUsers);
        Assert.Contains(user, factory.Discovery.DeletedUsers);
        Assert.Contains(user, factory.Notifications.DeletedUsers);
        Assert.Contains(user, factory.Catalog.DeletedUsers);
        Assert.Contains(user, factory.Identity.DeletedUsers);
        foreach (var key in keys)
        {
            Assert.False(factory.Files.Files.ContainsKey(key), key);
        }

        Assert.Contains(response.Headers.GetValues("Set-Cookie"), IsExpired);
    }

    [Fact]
    public async Task Delete_WithoutConfirm_OrWithoutTheIdentityProvider_DeletesNothing()
    {
        var user = NewUser();

        var unconfirmed = await SendAsync(factory.SessionCookie(user), new DeleteAccountV1Request(false));
        factory.Identity.Available = false;
        HttpResponseMessage unavailable;
        try
        {
            unavailable = await SendAsync(factory.SessionCookie(user), new DeleteAccountV1Request(true));
        }
        finally
        {
            factory.Identity.Available = true;
        }

        Assert.Equal(HttpStatusCode.BadRequest, unconfirmed.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, unavailable.StatusCode);
        Assert.Contains("IDENTITY_UNAVAILABLE", await unavailable.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.DoesNotContain(user, factory.Social.DeletedUsers);
        Assert.DoesNotContain(user, factory.Profiles.DeletedUsers);
    }

    private static bool IsExpired(string setCookie)
    {
        return setCookie.Contains("expires=Thu, 01 Jan 1970", StringComparison.OrdinalIgnoreCase);
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private static ProfileDto NewProfile(string userId)
    {
        return new ProfileDto(userId, "Da cancellare", new DateOnly(1990, 1, 1), null, new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private async Task<HttpResponseMessage> SendAsync(string cookie, object body)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/account/delete");
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-CSRF", "1");
        request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }
}
