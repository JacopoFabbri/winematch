import { WineEvent } from './api/events.models';
import { Drink, PoolCard, Profile, TopDrink } from './api/api.models';

/** Fixtures shared by the specs. */
export function testDrink(id: string, category: Drink['category'] = 'Wine'): Drink {
  return { id, category, name: `Drink ${id}`, producer: null, style: null, country: 'IT', region: null, abv: null, status: 'Approved', listed: true, source: 'Seed', image: null };
}

export function testProfile(userId: string, overrides: Partial<Profile> = {}): Profile {
  return {
    userId,
    displayName: `User ${userId}`,
    age: 30,
    birthDate: null,
    gender: null,
    city: { osmId: 'R1', name: 'Bologna', region: 'Emilia-Romagna', countryCode: 'IT', latitude: 44.49, longitude: 11.34 },
    bio: null,
    isMe: false,
    card: { wine: 3, beer: 0, amaro: 0 },
    likedByMe: null,
    ...overrides,
  };
}

export function testTop(drink: Drink, position: number, score: number): TopDrink {
  return { drink, position, score };
}

export function testCard(userId: string, kind: PoolCard['kind'] = 'Similar'): PoolCard {
  return { profile: testProfile(userId), top: [testTop(testDrink(`${userId}-d`), 1, 90)], affinity: 80, kind };
}

export function testEvent(id: string, overrides: Partial<WineEvent> = {}): WineEvent {
  return {
    id,
    organizer: { userId: 'org', displayName: 'Organizer', avatarUrl: null },
    title: `Event ${id}`,
    description: null,
    startsAt: '2027-03-01T19:00:00Z',
    endsAt: null,
    visibility: 'Public',
    city: { osmId: 'R1', name: 'Milano', countryCode: 'IT' },
    place: null,
    options: { answers: true, guestListVisible: false, guestsCanInvite: false, groupChat: false },
    sourceUrl: null,
    photos: [{ id: 'p1', width: 400, height: 300, url: `/api/v1/events/${id}/photos/p1` }],
    counts: { going: 0, maybe: 0, notGoing: 0, invited: 0, comments: 0 },
    viewerAnswer: null,
    invitedBy: null,
    isOrganizer: false,
    canInvite: true,
    canSeeGuests: false,
    createdAt: '2026-12-01T10:00:00Z',
    ...overrides,
  };
}
