using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Social;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Api.Clients.IMPL;

public sealed class EventsClient : DownstreamClient, IEventsClient
{
    private const string Base = "internal/events/";

    public EventsClient(HttpClient http) : base(http)
    {
    }

    public Task<EventDto> CreateAsync(string userId, SaveEventDto request, CancellationToken ct)
    {
        return PostAsync<SaveEventDto, EventDto>(User(userId) + "/events", request, ct);
    }

    public Task<EventDto> UpdateAsync(string userId, Guid eventId, SaveEventDto request, CancellationToken ct)
    {
        return PutAsync<SaveEventDto, EventDto>(Owned(userId, eventId), request, ct);
    }

    public Task<DeletedEventDto> DeleteAsync(string userId, Guid eventId, CancellationToken ct)
    {
        return DeleteAsync<DeletedEventDto>(Owned(userId, eventId), ct);
    }

    public Task<EventDto> AddPhotoAsync(string userId, Guid eventId, EventPhotoRefDto photo, CancellationToken ct)
    {
        return PostAsync<EventPhotoRefDto, EventDto>(Owned(userId, eventId) + "/photos", photo, ct);
    }

    public Task<EventDto> DeletePhotoAsync(string userId, Guid eventId, Guid photoId, CancellationToken ct)
    {
        return DeleteAsync<EventDto>(Owned(userId, eventId) + "/photos/" + photoId.ToString("D"), ct);
    }

    public Task<EventDto> GetAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        return GetAsync<EventDto>(Event(eventId) + "?viewerId=" + Uri.EscapeDataString(viewerId), ct);
    }

    public Task<EventPageDto> SearchAsync(string viewerId, EventSearchQuery query, CancellationToken ct)
    {
        var url = Base + "events?viewerId=" + Uri.EscapeDataString(viewerId)
            + Param("countryCode", query.CountryCode)
            + Param("cityOsmId", query.CityOsmId)
            + Param("from", query.From?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture))
            + Param("to", query.To?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        if (query.AfterAt is { } at && query.AfterId is { } id)
        {
            url += Param("afterAt", at.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)) + Param("afterId", id.ToString("D"));
        }

        return GetAsync<EventPageDto>(url + Param("limit", query.Limit?.ToString(CultureInfo.InvariantCulture)), ct);
    }

    public Task<EventListPageDto> ListByOrganizerAsync(string organizerId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        return GetAsync<EventListPageDto>(User(organizerId) + "/events?viewerId=" + Uri.EscapeDataString(viewerId) + Page(page, pageSize), ct);
    }

    public Task<InviteResultDto> InviteAsync(Guid eventId, string inviterId, InviteDto request, CancellationToken ct)
    {
        return PostAsync<InviteDto, InviteResultDto>(Event(eventId) + "/invitations?userId=" + Uri.EscapeDataString(inviterId), request, ct);
    }

    public Task<EventDto> AnswerAsync(Guid eventId, string userId, AnswerDto request, CancellationToken ct)
    {
        return PutAsync<AnswerDto, EventDto>(Answer(eventId, userId), request, ct);
    }

    public Task<EventDto> ClearAnswerAsync(Guid eventId, string userId, CancellationToken ct)
    {
        return DeleteAsync<EventDto>(Answer(eventId, userId), ct);
    }

    public Task<GuestListDto> ListGuestsAsync(Guid eventId, string viewerId, CancellationToken ct)
    {
        return GetAsync<GuestListDto>(Event(eventId) + "/guests?viewerId=" + Uri.EscapeDataString(viewerId), ct);
    }

    public Task<EventChatMembersDto> ListChatMembersAsync(Guid eventId, CancellationToken ct)
    {
        return GetAsync<EventChatMembersDto>(Event(eventId) + "/chat-members", ct);
    }

    public Task<InvitationPageDto> ListInvitationsAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return GetAsync<InvitationPageDto>(User(userId) + "/invitations?" + Page(page, pageSize).TrimStart('&'), ct);
    }

    public async Task<IReadOnlyList<EventDto>> ListInvitableAsync(string userId, CancellationToken ct)
    {
        return await GetAsync<List<EventDto>>(User(userId) + "/invitable", ct);
    }

    public async Task<IReadOnlyList<EventDto>> ListForPoolAsync(string userId, string? countryCode, string? cityOsmId, int limit, CancellationToken ct)
    {
        var url = User(userId) + "/pool?limit=" + limit.ToString(CultureInfo.InvariantCulture) + Param("countryCode", countryCode) + Param("cityOsmId", cityOsmId);
        return await GetAsync<List<EventDto>>(url, ct);
    }

    public Task MarkPoolSeenAsync(string userId, MarkPoolEventsSeenDto request, CancellationToken ct)
    {
        return PostAsync(User(userId) + "/pool/seen", request, ct);
    }

    public Task<EventCommentPageDto> ListCommentsAsync(Guid eventId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        return GetAsync<EventCommentPageDto>(Event(eventId) + "/comments?viewerId=" + Uri.EscapeDataString(viewerId) + Page(page, pageSize), ct);
    }

    public Task<EventCommentDto> GetCommentAsync(Guid eventId, Guid commentId, string viewerId, CancellationToken ct)
    {
        return GetAsync<EventCommentDto>(Event(eventId) + "/comments/" + commentId.ToString("D") + "?viewerId=" + Uri.EscapeDataString(viewerId), ct);
    }

    public Task<EventCommentDto> AddCommentAsync(Guid eventId, string userId, AddCommentDto request, CancellationToken ct)
    {
        return PostAsync<AddCommentDto, EventCommentDto>(Event(eventId) + "/comments?userId=" + Uri.EscapeDataString(userId), request, ct);
    }

    public Task DeleteCommentAsync(Guid eventId, Guid commentId, string userId, CancellationToken ct)
    {
        return DeleteAsync(Event(eventId) + "/comments/" + commentId.ToString("D") + "?userId=" + Uri.EscapeDataString(userId), ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/events/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task<EventsUserDataDto> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync<EventsUserDataDto>(User(userId) + "/data", ct);
    }

    private static string User(string userId)
    {
        return Base + "users/" + Uri.EscapeDataString(userId);
    }

    private static string Owned(string userId, Guid eventId)
    {
        return User(userId) + "/events/" + eventId.ToString("D");
    }

    private static string Event(Guid eventId)
    {
        return Base + "events/" + eventId.ToString("D");
    }

    private static string Answer(Guid eventId, string userId)
    {
        return Event(eventId) + "/answers/" + Uri.EscapeDataString(userId);
    }

    private static string Param(string name, string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? string.Empty : "&" + name + "=" + Uri.EscapeDataString(value);
    }

    private static string Page(int? page, int? pageSize)
    {
        return Param("page", page?.ToString(CultureInfo.InvariantCulture)) + Param("pageSize", pageSize?.ToString(CultureInfo.InvariantCulture));
    }
}
