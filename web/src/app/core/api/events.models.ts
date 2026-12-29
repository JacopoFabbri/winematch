/** Mirrors the gateway's event DTOs (`/api/v1/events`). */

import type { PostPlace, PostUser } from './social.models';

export type EventVisibility = 'Public' | 'Private';
export type EventAnswer = 'Going' | 'Maybe' | 'NotGoing';
export type InviteVia = 'Forward' | 'Pool';

export interface EventCity {
  readonly osmId: string;
  readonly name: string;
  readonly countryCode: string;
}

/** What the organizer turns on; all off by default. The group chat is stored but not there yet. */
export interface EventOptions {
  readonly answers: boolean;
  readonly guestListVisible: boolean;
  readonly guestsCanInvite: boolean;
  readonly groupChat: boolean;
}

export const NO_OPTIONS: EventOptions = { answers: false, guestListVisible: false, guestsCanInvite: false, groupChat: false };

export interface EventPhoto {
  readonly id: string;
  readonly width: number;
  readonly height: number;
  readonly url: string;
}

export interface EventCounts {
  readonly going: number;
  readonly maybe: number;
  readonly notGoing: number;
  readonly invited: number;
  readonly comments: number;
}

export interface WineEvent {
  readonly id: string;
  /** Only the name: events never show personal photos. */
  readonly organizer: PostUser;
  readonly title: string;
  readonly description: string | null;
  readonly startsAt: string;
  readonly endsAt: string | null;
  readonly visibility: EventVisibility;
  readonly city: EventCity;
  readonly place: PostPlace | null;
  readonly options: EventOptions;
  readonly sourceUrl: string | null;
  readonly photos: readonly EventPhoto[];
  readonly counts: EventCounts;
  readonly viewerAnswer: EventAnswer | null;
  readonly invitedBy: PostUser | null;
  readonly isOrganizer: boolean;
  readonly canInvite: boolean;
  readonly canSeeGuests: boolean;
  readonly createdAt: string;
}

export interface EventCursor {
  readonly at: string;
  readonly id: string;
}

export interface EventPage {
  readonly items: readonly WineEvent[];
  readonly next: EventCursor | null;
}

export interface EventListPage {
  readonly items: readonly WineEvent[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

export interface EventSearch {
  readonly countryCode: string | null;
  readonly cityOsmId: string | null;
  /** yyyy-mm-dd */
  readonly from: string | null;
  /** yyyy-mm-dd, included. */
  readonly to: string | null;
}

export interface SaveEventRequest {
  readonly title: string;
  readonly description: string | null;
  readonly startsAt: string;
  readonly endsAt: string | null;
  readonly visibility: EventVisibility;
  readonly city: EventCity | null;
  readonly place: PostPlace | null;
  readonly options: EventOptions;
  readonly sourceUrl: string | null;
}

/** The group chat of an event for this user; only `Open` has the chat. */
export interface EventChat {
  readonly status: 'Off' | 'NotOpen' | 'NotGoing' | 'Full' | 'Open';
  readonly chatId: string | null;
}

export interface Invitation {
  readonly event: WineEvent;
  readonly invitedBy: PostUser;
  readonly createdAt: string;
}

export interface InvitationPage {
  readonly items: readonly Invitation[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

export interface Guest {
  readonly user: PostUser;
  readonly answer: EventAnswer | null;
  readonly invitedBy: PostUser | null;
}

export interface InviteResult {
  readonly created: boolean;
  /** "Pool": the chat the event was sent in. */
  readonly chatId: string | null;
}

export interface ImportedEvent {
  readonly found: boolean;
  readonly title: string | null;
  readonly description: string | null;
  /** The preview image as a data: URL. */
  readonly imageDataUrl: string | null;
  readonly sourceUrl: string;
}

export const EVENT_TITLE_MAX = 120;
export const EVENT_DESCRIPTION_MAX = 4000;
export const MAX_EVENT_PHOTOS = 6;
