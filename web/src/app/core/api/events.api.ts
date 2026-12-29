import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  EventAnswer,
  EventChat,
  EventCursor,
  EventListPage,
  EventPage,
  EventSearch,
  Guest,
  ImportedEvent,
  InvitationPage,
  InviteResult,
  InviteVia,
  SaveEventRequest,
  WineEvent,
} from './events.models';
import { CommentPage, PostComment } from './social.models';

const EVENTS = '/api/v1/events';

/** Events: create and change, search, invitations, answers, guests, comments and the import from a link. */
@Injectable({ providedIn: 'root' })
export class EventsApi {
  private readonly http = inject(HttpClient);

  /** Multipart: the event as JSON in `event`, then one `photo` part per photo (1 to 6). */
  create(request: SaveEventRequest, photos: readonly File[]): Promise<WineEvent> {
    const form = new FormData();
    form.append('event', new Blob([JSON.stringify(request)], { type: 'application/json' }));
    for (const photo of photos) {
      form.append('photo', photo, photo.name);
    }
    return firstValueFrom(this.http.post<WineEvent>(EVENTS, form));
  }

  update(eventId: string, request: SaveEventRequest): Promise<WineEvent> {
    return firstValueFrom(this.http.put<WineEvent>(`${EVENTS}/${eventId}`, request));
  }

  delete(eventId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${EVENTS}/${eventId}`));
  }

  addPhoto(eventId: string, file: Blob): Promise<WineEvent> {
    return firstValueFrom(this.http.post<WineEvent>(`${EVENTS}/${eventId}/photos`, file, { headers: { 'Content-Type': file.type || 'application/octet-stream' } }));
  }

  deletePhoto(eventId: string, photoId: string): Promise<WineEvent> {
    return firstValueFrom(this.http.delete<WineEvent>(`${EVENTS}/${eventId}/photos/${photoId}`));
  }

  get(eventId: string): Promise<WineEvent> {
    return firstValueFrom(this.http.get<WineEvent>(`${EVENTS}/${eventId}`));
  }

  search(filters: EventSearch, after: EventCursor | null): Promise<EventPage> {
    let params = new HttpParams();
    for (const [key, value] of Object.entries(filters)) {
      if (value) {
        params = params.set(key, value);
      }
    }
    if (after) {
      params = params.set('afterAt', after.at).set('afterId', after.id);
    }
    return firstValueFrom(this.http.get<EventPage>(`${EVENTS}/search`, { params }));
  }

  /** The events of a profile the viewer may see ("me" for the own ones). */
  byProfile(userId: string, page = 1): Promise<EventListPage> {
    return firstValueFrom(this.http.get<EventListPage>(`/api/v1/profiles/${encodeURIComponent(userId)}/events`, { params: { page } }));
  }

  invitations(page = 1): Promise<InvitationPage> {
    return firstValueFrom(this.http.get<InvitationPage>(`${EVENTS}/invitations`, { params: { page } }));
  }

  /** Upcoming events the user may invite someone to. */
  invitable(): Promise<WineEvent[]> {
    return firstValueFrom(this.http.get<WineEvent[]>(`${EVENTS}/invitable`));
  }

  invite(eventId: string, userId: string, via: InviteVia): Promise<InviteResult> {
    return firstValueFrom(this.http.post<InviteResult>(`${EVENTS}/${eventId}/invitations`, { userId, via }));
  }

  answer(eventId: string, answer: EventAnswer): Promise<WineEvent> {
    return firstValueFrom(this.http.put<WineEvent>(`${EVENTS}/${eventId}/answer`, { answer }));
  }

  clearAnswer(eventId: string): Promise<WineEvent> {
    return firstValueFrom(this.http.delete<WineEvent>(`${EVENTS}/${eventId}/answer`));
  }

  guests(eventId: string): Promise<{ readonly items: readonly Guest[] }> {
    return firstValueFrom(this.http.get<{ readonly items: readonly Guest[] }>(`${EVENTS}/${eventId}/guests`));
  }

  chat(eventId: string): Promise<EventChat> {
    return firstValueFrom(this.http.get<EventChat>(`${EVENTS}/${eventId}/chat`));
  }

  /** Only the organizer; the chat already open is returned as it is. */
  openChat(eventId: string): Promise<EventChat> {
    return firstValueFrom(this.http.post<EventChat>(`${EVENTS}/${eventId}/chat`, null));
  }

  comments(eventId: string, page = 1): Promise<CommentPage> {
    return firstValueFrom(this.http.get<CommentPage>(`${EVENTS}/${eventId}/comments`, { params: { page } }));
  }

  addComment(eventId: string, text: string): Promise<PostComment> {
    return firstValueFrom(this.http.post<PostComment>(`${EVENTS}/${eventId}/comments`, { text }));
  }

  deleteComment(eventId: string, commentId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${EVENTS}/${eventId}/comments/${commentId}`));
  }

  import(url: string): Promise<ImportedEvent> {
    return firstValueFrom(this.http.post<ImportedEvent>(`${EVENTS}/import`, { url }));
  }
}
