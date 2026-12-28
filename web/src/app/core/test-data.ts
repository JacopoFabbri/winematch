import { Drink, PoolCard, Profile, TopDrink } from './api/api.models';

/** Fixtures shared by the specs. */
export function testDrink(id: string, category: Drink['category'] = 'Wine'): Drink {
  return { id, category, name: `Drink ${id}`, producer: null, style: null, country: 'IT', region: null, abv: null, status: 'Approved' };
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
