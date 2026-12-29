using System.Globalization;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using WineMatch.Events.Models;
using WineMatch.Events.Repositories;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Events.Tests;

/// <summary>The internal API on a real PostgreSQL. Skipped without Docker.</summary>
public sealed class EventApiTests : IClassFixture<EventsFactory>
{
    private static readonly string[] ExpectedProblems =
        ["title:REQUIRED", "startsAt:OUT_OF_RANGE", "endsAt:OUT_OF_RANGE", "visibility:INVALID_FORMAT", "city:INVALID_FORMAT", "place:INVALID_FORMAT", "sourceUrl:INVALID_FORMAT", "photos:REQUIRED"];

    private readonly EventsFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public EventApiTests(EventsFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public void Migrations_MatchTheModel()
    {
        using var db = new EventsDbContextDesignTimeFactory().CreateDbContext([]);

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Create_IsIdempotent_PublicIsSeenByAll_PrivateOnlyByInvited()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (NewUser(), NewUser(), NewUser());
        var request = NewRequest("Private") with { Title = "  Degustazione  ", Place = new EventPlace("N1", "Enoteca", "Bologna", "it", 44.49, 11.34) };

        var created = await CreateAsync(client, anna, request);
        var again = await CreateAsync(client, anna, request);
        var byStranger = await client.GetAsync($"internal/events/events/{created.Id}?viewerId={bruno}", Ct);
        var invite = await client.PostAsJsonAsync($"internal/events/events/{created.Id}/invitations?userId={anna}", new InviteRequest(bruno, "Forward"), Json.Options, Ct);
        var byInvited = await client.GetFromJsonAsync<EventView>($"internal/events/events/{created.Id}?viewerId={bruno}", Json.Options, Ct);
        var publicOne = await CreateAsync(client, anna, NewRequest("Public"));
        var publicByStranger = await client.GetAsync($"internal/events/events/{publicOne.Id}?viewerId={carla}", Ct);

        Assert.Equal("Degustazione", created.Title);
        Assert.Equal("IT", created.Place!.CountryCode);
        Assert.Equal(created.Id, again.Id);
        Assert.Single(created.Photos);
        Assert.Equal(EventOptions.None, created.Options);
        Assert.Equal(HttpStatusCode.NotFound, byStranger.StatusCode);
        Assert.Equal(ErrorCodes.EventNotFound, await ProblemReader.CodeAsync(byStranger));
        Assert.Equal(HttpStatusCode.OK, invite.StatusCode);
        Assert.Equal(anna, byInvited!.ViewerInvitedBy);
        Assert.False(byInvited.ViewerCanInvite);
        Assert.Equal(1, byInvited.Counts.Invited);
        Assert.Equal(HttpStatusCode.OK, publicByStranger.StatusCode);
        Assert.Single(_factory.Publisher.OfType<EventInvited>(), m => m.EventId == created.Id && m.InviteeId == bruno && m.Source == "Forward");
    }

    [Fact]
    public async Task InvalidEvent_ListsEveryProblem()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var past = DateTimeOffset.UtcNow.AddDays(-3);
        var bad = NewRequest("Public") with
        {
            Title = "  ",
            StartsAt = past,
            EndsAt = past.AddDays(-1),
            Visibility = "Secret",
            City = new EventCity("R1", "Bologna", "ITA"),
            Place = new EventPlace("", "x", null, null, 0, 0),
            SourceUrl = "http://instagram.com/p/1",
            Photos = [],
        };

        var response = await client.PostAsJsonAsync($"internal/events/users/{NewUser()}/events", bad, Json.Options, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ExpectedProblems, await ProblemReader.ProblemsAsync(response));
    }

    [Fact]
    public async Task Invitations_FollowTheRulesOfTheOrganizer()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno, carla, dario) = (NewUser(), NewUser(), NewUser(), NewUser());
        var closed = await CreateAsync(client, anna, NewRequest("Private"));
        var open = await CreateAsync(client, anna, NewRequest("Private") with { Options = new EventOptions(false, false, true, false) });
        await InviteAsync(client, closed.Id, anna, bruno);
        await InviteAsync(client, open.Id, anna, bruno);

        var forbidden = await client.PostAsJsonAsync($"internal/events/events/{closed.Id}/invitations?userId={bruno}", new InviteRequest(carla, "Forward"), Json.Options, Ct);
        var allowed = await InviteAsync(client, open.Id, bruno, carla);
        var twice = await InviteAsync(client, open.Id, anna, carla);
        var organizer = await InviteAsync(client, open.Id, bruno, anna);
        var self = await client.PostAsJsonAsync($"internal/events/events/{open.Id}/invitations?userId={bruno}", new InviteRequest(bruno, "Forward"), Json.Options, Ct);
        var stranger = await client.PostAsJsonAsync($"internal/events/events/{closed.Id}/invitations?userId={dario}", new InviteRequest(carla, "Forward"), Json.Options, Ct);
        var received = await client.GetFromJsonAsync<InvitationPage>($"internal/events/users/{carla}/invitations", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
        Assert.Equal(ErrorCodes.EventInviteForbidden, await ProblemReader.CodeAsync(forbidden));
        Assert.True(allowed.Created);
        Assert.False(twice.Created);
        Assert.False(organizer.Created);
        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
        var invitation = Assert.Single(received!.Items);
        Assert.Equal(open.Id, invitation.Event.Id);
        Assert.Equal(bruno, invitation.InviterId);
    }

    [Fact]
    public async Task Answers_OnlyWhenTurnedOn_CountAndNotify_AndTheGuestListFollowsTheOption()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno, carla, dario) = (NewUser(), NewUser(), NewUser(), NewUser());
        var silent = await CreateAsync(client, anna, NewRequest("Public"));
        var rsvp = await CreateAsync(client, anna, NewRequest("Public") with { Options = new EventOptions(true, true, false, false) });
        var hidden = await CreateAsync(client, anna, NewRequest("Public") with { Options = new EventOptions(true, false, false, false) });

        var disabled = await client.PutAsJsonAsync($"internal/events/events/{silent.Id}/answers/{bruno}", new AnswerRequest("Going"), Json.Options, Ct);
        var byOrganizer = await client.PutAsJsonAsync($"internal/events/events/{rsvp.Id}/answers/{anna}", new AnswerRequest("Going"), Json.Options, Ct);
        await AnswerAsync(client, rsvp.Id, bruno, "Going");
        await AnswerAsync(client, rsvp.Id, bruno, "Going");
        var maybe = await AnswerAsync(client, rsvp.Id, carla, "Maybe");
        await InviteAsync(client, rsvp.Id, anna, dario);
        var guests = await client.GetFromJsonAsync<GuestList>($"internal/events/events/{rsvp.Id}/guests?viewerId={bruno}", Json.Options, Ct);
        var guestsOfStranger = await client.GetAsync($"internal/events/events/{rsvp.Id}/guests?viewerId={NewUser()}", Ct);
        await AnswerAsync(client, hidden.Id, bruno, "Going");
        var hiddenGuests = await client.GetAsync($"internal/events/events/{hidden.Id}/guests?viewerId={bruno}", Ct);
        var organizerGuests = await client.GetFromJsonAsync<GuestList>($"internal/events/events/{hidden.Id}/guests?viewerId={anna}", Json.Options, Ct);
        var cleared = await client.DeleteFromJsonAsync<EventView>($"internal/events/events/{rsvp.Id}/answers/{carla}", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Conflict, disabled.StatusCode);
        Assert.Equal(ErrorCodes.EventAnswersDisabled, await ProblemReader.CodeAsync(disabled));
        Assert.Equal(HttpStatusCode.Forbidden, byOrganizer.StatusCode);
        Assert.Equal("Maybe", maybe.ViewerAnswer);
        Assert.Equal(1, maybe.Counts.Going);
        Assert.Equal(1, maybe.Counts.Maybe);
        Assert.Equal(3, guests!.Items.Count);
        Assert.Contains(guests.Items, g => g.UserId == dario && g.InvitedBy == anna && g.Answer is null);
        Assert.Equal(HttpStatusCode.Forbidden, guestsOfStranger.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, hiddenGuests.StatusCode);
        Assert.Equal(ErrorCodes.EventGuestsPrivate, await ProblemReader.CodeAsync(hiddenGuests));
        Assert.Single(organizerGuests!.Items);
        Assert.Null(cleared!.ViewerAnswer);
        // One message per change: the repeated "Going" is not one.
        Assert.Single(_factory.Publisher.OfType<EventAnswered>(), m => m.EventId == rsvp.Id && m.UserId == bruno);
        Assert.Contains(_factory.Publisher.OfType<EventAnswered>(), m => m.EventId == rsvp.Id && m.UserId == carla && m.Answer is null);
    }

    [Fact]
    public async Task Search_FiltersAndPages_AndThePoolSkipsOwnSeenAndAnswered()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        var city = new EventCity("R" + Guid.NewGuid().ToString("N")[..10], "Paese", "SM");
        var start = DateTimeOffset.UtcNow.AddDays(10);
        var first = await CreateAsync(client, anna, NewRequest("Public") with { City = city, StartsAt = start });
        var second = await CreateAsync(client, anna, NewRequest("Public") with { City = city, StartsAt = start.AddDays(1), Options = new EventOptions(true, false, false, false) });
        var third = await CreateAsync(client, anna, NewRequest("Public") with { City = city, StartsAt = start.AddDays(20) });
        await CreateAsync(client, anna, NewRequest("Private") with { City = city, StartsAt = start });
        var own = await CreateAsync(client, bruno, NewRequest("Public") with { City = city, StartsAt = start });

        var page1 = await client.GetFromJsonAsync<EventPage>($"internal/events/events?viewerId={bruno}&cityOsmId={city.OsmId}&limit=2", Json.Options, Ct);
        var next = page1!.Next!;
        var page2 = await client.GetFromJsonAsync<EventPage>(
            $"internal/events/events?viewerId={bruno}&cityOsmId={city.OsmId}&limit=2&afterAt={Uri.EscapeDataString(next.At.ToString("O", CultureInfo.InvariantCulture))}&afterId={next.Id}", Json.Options, Ct);
        var to = DateOnly.FromDateTime(start.AddDays(5).UtcDateTime).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var window = await client.GetFromJsonAsync<EventPage>($"internal/events/events?viewerId={bruno}&countryCode=sm&to={to}", Json.Options, Ct);
        await AnswerAsync(client, second.Id, bruno, "NotGoing");
        var seen = await client.PostAsJsonAsync($"internal/events/users/{bruno}/pool/seen", new MarkPoolSeenRequest([first.Id]), Json.Options, Ct);
        var pool = await client.GetFromJsonAsync<List<EventView>>($"internal/events/users/{bruno}/pool?countryCode=SM&cityOsmId={city.OsmId}", Json.Options, Ct);
        var invitable = await client.GetFromJsonAsync<List<EventView>>($"internal/events/users/{bruno}/invitable", Json.Options, Ct);

        // Same start: the id breaks the tie.
        Assert.Equal(new[] { first.Id, own.Id }.Order(), page1.Items.Select(e => e.Id));
        Assert.Equal(2, page2!.Items.Count);
        Assert.Contains(page2.Items, e => e.Id == third.Id);
        Assert.DoesNotContain(window!.Items, e => e.Id == third.Id);
        Assert.Contains(window.Items, e => e.Id == first.Id);
        Assert.Equal(HttpStatusCode.NoContent, seen.StatusCode);
        Assert.Equal([third.Id], pool!.Select(e => e.Id).ToList());
        Assert.Equal([own.Id], invitable!.Select(e => e.Id).ToList());
    }

    [Fact]
    public async Task Comments_NotifyTheOrganizer_AndOnlyAuthorOrOrganizerDelete()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (NewUser(), NewUser(), NewUser());
        var item = await CreateAsync(client, anna, NewRequest("Public"));
        var commentId = Guid.NewGuid();

        var added = await client.PostAsJsonAsync($"internal/events/events/{item.Id}/comments?userId={bruno}", new AddCommentRequest(commentId, "  Ci sono!  "), Json.Options, Ct);
        await client.PostAsJsonAsync($"internal/events/events/{item.Id}/comments?userId={bruno}", new AddCommentRequest(commentId, "Ci sono!"), Json.Options, Ct);
        var byOther = await client.DeleteAsync($"internal/events/events/{item.Id}/comments/{commentId}?userId={carla}", Ct);
        var page = await client.GetFromJsonAsync<CommentPage>($"internal/events/events/{item.Id}/comments?viewerId={carla}", Json.Options, Ct);
        var one = await client.GetFromJsonAsync<CommentView>($"internal/events/events/{item.Id}/comments/{commentId}?viewerId={carla}", Json.Options, Ct);
        Assert.Equal((bruno, "Ci sono!"), (one!.AuthorId, one.Text));
        var unknown = await client.GetAsync($"internal/events/events/{item.Id}/comments/{Guid.NewGuid()}?viewerId={carla}", Ct);
        Assert.Equal(ErrorCodes.CommentNotFound, await ProblemReader.CodeAsync(unknown));
        var byOrganizer = await client.DeleteAsync($"internal/events/events/{item.Id}/comments/{commentId}?userId={anna}", Ct);

        Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        Assert.Equal("Ci sono!", Assert.Single(page!.Items).Text);
        Assert.Equal(HttpStatusCode.NotFound, byOther.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, byOrganizer.StatusCode);
        Assert.Single(_factory.Publisher.OfType<EventCommented>(), m => m.EventId == item.Id);
    }

    [Fact]
    public async Task Photos_AreBetweenOneAndSix_AndUpdateAndDeleteAreOnlyForTheOrganizer()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        var item = await CreateAsync(client, anna, NewRequest("Public"));
        for (var i = 1; i < SocialEvent.MaxPhotos; i++)
        {
            var added = await client.PostAsJsonAsync($"internal/events/users/{anna}/events/{item.Id}/photos", new EventPhotoRef(Guid.NewGuid(), 800, 600), Json.Options, Ct);
            Assert.Equal(HttpStatusCode.OK, added.StatusCode);
        }

        var tooMany = await client.PostAsJsonAsync($"internal/events/users/{anna}/events/{item.Id}/photos", new EventPhotoRef(Guid.NewGuid(), 800, 600), Json.Options, Ct);
        var full = await client.GetFromJsonAsync<EventView>($"internal/events/events/{item.Id}?viewerId={anna}", Json.Options, Ct);
        foreach (var photo in full!.Photos.Skip(1))
        {
            await client.DeleteAsync($"internal/events/users/{anna}/events/{item.Id}/photos/{photo.PhotoId}", Ct);
        }

        var last = await client.DeleteAsync($"internal/events/users/{anna}/events/{item.Id}/photos/{full.Photos[0].PhotoId}", Ct);
        var updateByOther = await client.PutAsJsonAsync($"internal/events/users/{bruno}/events/{item.Id}", NewRequest("Public"), Json.Options, Ct);
        var updated = await client.PutAsJsonAsync($"internal/events/users/{anna}/events/{item.Id}", NewRequest("Private") with { Title = "Nuovo titolo", Photos = null }, Json.Options, Ct);
        var deleteByOther = await client.DeleteAsync($"internal/events/users/{bruno}/events/{item.Id}", Ct);
        var deleted = await client.DeleteFromJsonAsync<DeletedEvent>($"internal/events/users/{anna}/events/{item.Id}", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        Assert.Equal(ErrorCodes.EventPhotoLimitReached, await ProblemReader.CodeAsync(tooMany));
        Assert.Equal(SocialEvent.MaxPhotos, full.Photos.Count);
        Assert.Equal(HttpStatusCode.Conflict, last.StatusCode);
        Assert.Equal(ErrorCodes.EventPhotoRequired, await ProblemReader.CodeAsync(last));
        Assert.Equal(HttpStatusCode.NotFound, updateByOther.StatusCode);
        Assert.Equal("Nuovo titolo", (await updated.Content.ReadFromJsonAsync<EventView>(Json.Options, Ct))!.Title);
        Assert.Equal(HttpStatusCode.NotFound, deleteByOther.StatusCode);
        Assert.Equal([full.Photos[0].PhotoId], deleted!.PhotoIds);
        Assert.Single(_factory.Publisher.OfType<EventDeleted>(), m => m.EventId == item.Id);
    }

    [Fact]
    public async Task UserData_Export_HasTheOwnEventsWithPhotos_TheAnswersAndTheComments()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        var own = await CreateAsync(client, anna, NewRequest("Public"));
        var other = await CreateAsync(client, bruno, NewRequest("Public") with { Options = new EventOptions(true, false, false, false) });
        await AnswerAsync(client, other.Id, anna, "Going");
        await client.PostAsJsonAsync($"internal/events/events/{other.Id}/comments?userId={anna}", new AddCommentRequest(Guid.NewGuid(), "Ciao"), Json.Options, Ct);

        var export = await client.GetFromJsonAsync<UserDataExport>($"internal/events/users/{anna}/export", Json.Options, Ct);

        Assert.Equal(own.Id, Assert.Single(export!.Events).Id);
        Assert.Equal(own.Photos.Count, export.Photos.Count);
        Assert.Equal(other.Id, Assert.Single(export.Responses).EventId);
        Assert.Equal("Ciao", Assert.Single(export.Comments).Text);
    }

    [Fact]
    public async Task UserData_DeletesEventsInvitationsAnswersAndComments_Idempotently()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno) = (NewUser(), NewUser());
        var own = await CreateAsync(client, anna, NewRequest("Public"));
        var other = await CreateAsync(client, bruno, NewRequest("Public") with { Options = new EventOptions(true, false, false, false) });
        await InviteAsync(client, other.Id, bruno, anna);
        await AnswerAsync(client, other.Id, anna, "Going");
        await client.PostAsJsonAsync($"internal/events/events/{other.Id}/comments?userId={anna}", new AddCommentRequest(Guid.NewGuid(), "Ciao"), Json.Options, Ct);

        var first = await client.DeleteFromJsonAsync<UserDataDeletion>($"internal/events/users/{anna}/data", Json.Options, Ct);
        var second = await client.DeleteFromJsonAsync<UserDataDeletion>($"internal/events/users/{anna}/data", Json.Options, Ct);
        var after = await client.GetFromJsonAsync<EventView>($"internal/events/events/{other.Id}?viewerId={bruno}", Json.Options, Ct);

        Assert.Equal(new UserDataDeletion(1, 1, 1, 1, 0, first!.Photos), first);
        Assert.Equal(own.Photos.Select(p => new DeletedEventPhoto(own.Id, p.PhotoId)).ToList(), first.Photos);
        Assert.Equal(new UserDataDeletion(0, 0, 0, 0, 0, []), second! with { Photos = [] });
        Assert.Equal(new EventCounts(0, 0, 0, 0, 0), after!.Counts);
    }

    [Fact]
    public async Task ChatMembers_AreWhoGoesInOrder_AndStillSeesTheEvent()
    {
        Assert.SkipWhen(!_factory.Available, "Docker is not available.");
        var client = _factory.CreateClient();
        var (anna, bruno, carla, dario) = (NewUser(), NewUser(), NewUser(), NewUser());
        var request = NewRequest("Public") with { Options = new EventOptions(true, false, false, true) };
        var item = await CreateAsync(client, anna, request);
        await AnswerAsync(client, item.Id, carla, "Going");
        await AnswerAsync(client, item.Id, bruno, "Going");
        await AnswerAsync(client, item.Id, dario, "Maybe");

        var open = await client.GetFromJsonAsync<EventChatMembers>($"internal/events/events/{item.Id}/chat-members", Json.Options, Ct);
        await InviteAsync(client, item.Id, anna, bruno);
        (await client.PutAsJsonAsync($"internal/events/users/{anna}/events/{item.Id}", request with { Visibility = "Private", Options = new EventOptions(false, false, false, true) }, Json.Options, Ct)).EnsureSuccessStatusCode();
        var closed = await client.GetFromJsonAsync<EventChatMembers>($"internal/events/events/{item.Id}/chat-members", Json.Options, Ct);
        var missing = await client.GetAsync($"internal/events/events/{Guid.NewGuid()}/chat-members", Ct);

        Assert.Equal((anna, "Serata Barolo", true), (open!.OrganizerId, open.Title, open.Open));
        Assert.Equal([carla, bruno], open.UserIds);
        // Private now: Carla was never invited. Without answers there is no group chat.
        Assert.Equal([bruno], closed!.UserIds);
        Assert.False(closed.Open);
        Assert.Equal(ErrorCodes.EventNotFound, await ProblemReader.CodeAsync(missing));
    }

    private static string NewUser()
    {
        return "u-" + Guid.NewGuid().ToString("N")[..12];
    }

    private static SaveEventRequest NewRequest(string visibility)
    {
        return new SaveEventRequest(
            Guid.NewGuid(),
            "Serata Barolo",
            "Tre annate a confronto.",
            DateTimeOffset.UtcNow.AddDays(7),
            null,
            visibility,
            new EventCity("R42898", "Bologna", "IT"),
            null,
            null,
            null,
            [new EventPhotoRef(Guid.NewGuid(), 1200, 800)]);
    }

    private static async Task<EventView> CreateAsync(HttpClient client, string userId, SaveEventRequest request)
    {
        var response = await client.PostAsJsonAsync($"internal/events/users/{userId}/events", request, Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EventView>(Json.Options, Ct))!;
    }

    private static async Task<InviteResult> InviteAsync(HttpClient client, Guid eventId, string inviterId, string inviteeId)
    {
        var response = await client.PostAsJsonAsync($"internal/events/events/{eventId}/invitations?userId={inviterId}", new InviteRequest(inviteeId, "Forward"), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<InviteResult>(Json.Options, Ct))!;
    }

    private static async Task<EventView> AnswerAsync(HttpClient client, Guid eventId, string userId, string answer)
    {
        var response = await client.PutAsJsonAsync($"internal/events/events/{eventId}/answers/{userId}", new AnswerRequest(answer), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EventView>(Json.Options, Ct))!;
    }
}
