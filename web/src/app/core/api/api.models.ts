import type { WineEvent } from './events.models';
import type { FollowCounts, ProfilePhoto, Relation } from './social.models';

/** Public v1 contracts of the gateway (WineMatch.Api/Models/V1). */

export type DrinkCategory = 'Wine' | 'Beer' | 'Amaro';
export const DRINK_CATEGORIES: readonly DrinkCategory[] = ['Wine', 'Beer', 'Amaro'];

export type DrinkStatus = 'Approved' | 'Pending' | 'Rejected';
export type DrinkSource = 'Seed' | 'User' | 'OpenFoodFacts' | 'Wikidata';
export type ReviewOrigin = 'User' | 'Import';

/** Label photos given up after failed downloads (or just put back in the queue). */
export interface LabelImageFailures {
  readonly count: number;
}

/** The label photo; credit, license and sourceUrl are set for photos copied from an open source. */
export interface DrinkImage {
  readonly url: string;
  readonly thumbUrl: string;
  readonly credit: string | null;
  readonly license: string | null;
  readonly sourceUrl: string | null;
}
export type Gender = 'Man' | 'Woman' | 'NonBinary';
export const GENDERS: readonly Gender[] = ['Man', 'Woman', 'NonBinary'];

/** Longest label text the catalog reads (the same limit as the server). */
export const LABEL_TEXT_MAX = 4000;

/** A drink of the catalog for a scanned label; `score` is how much of its name and producer the label shows, 0-100. */
export interface LabelMatch {
  readonly drink: Drink;
  readonly score: number;
}

export interface LabelMatches {
  readonly items: readonly LabelMatch[];
  readonly vintage: number | null;
  readonly abv: number | null;
}

export interface Drink {
  readonly id: string;
  readonly category: DrinkCategory;
  readonly name: string;
  readonly producer: string | null;
  readonly style: string | null;
  readonly country: string | null;
  readonly region: string | null;
  readonly abv: number | null;
  readonly status: DrinkStatus;
  /** Usable by everyone: approved, or imported and complete but still to be checked by an admin. */
  readonly listed: boolean;
  readonly source: DrinkSource;
  readonly image: DrinkImage | null;
}

export interface Page<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

/** What an admin corrects on a drink in review; a null producer or country clears it. */
export interface CorrectDrinkRequest {
  readonly category: DrinkCategory;
  readonly name: string | null;
  readonly producer: string | null;
  readonly country: string | null;
}

export interface ProposeDrinkRequest {
  readonly category: DrinkCategory;
  readonly name: string | null;
  readonly producer: string | null;
  readonly style: string | null;
  readonly country: string | null;
  readonly region: string | null;
  readonly abv: number | null;
}

export interface City {
  readonly osmId: string;
  readonly name: string;
  readonly region: string | null;
  readonly countryCode: string;
  readonly latitude: number;
  readonly longitude: number;
}

export interface Place {
  readonly city: City;
  readonly country: string | null;
}

export interface CardSummary {
  readonly wine: number;
  readonly beer: number;
  readonly amaro: number;
}

export interface Profile {
  readonly userId: string;
  readonly displayName: string;
  readonly age: number;
  /** Only in the own profile. */
  readonly birthDate: string | null;
  readonly gender: Gender | null;
  readonly city: City;
  readonly bio: string | null;
  readonly isMe: boolean;
  readonly card: CardSummary;
  /** Whether the viewer liked this taste card; null on the own profile and in lists. */
  readonly likedByMe: boolean | null;
  /** Follow state between the viewer and the owner; absent on the own profile and in lists. */
  readonly relation?: Relation | null;
  readonly follows?: FollowCounts | null;
  /** Only for the owner and accepted followers. */
  readonly photos?: readonly ProfilePhoto[] | null;
  /** The first photo, only for the owner and accepted followers: the others see initials. */
  readonly avatarUrl?: string | null;
}

export interface SaveProfileRequest {
  readonly displayName: string | null;
  readonly birthDate: string | null;
  readonly gender: Gender | null;
  readonly city: City | null;
  readonly bio: string | null;
}

export interface Vintage {
  readonly year: number;
  readonly score: number;
  readonly note: string | null;
}

export interface TasteEntry {
  readonly drink: Drink;
  readonly position: number;
  readonly score: number;
  readonly note: string | null;
  readonly vintages: readonly Vintage[];
}

export interface TasteScore {
  readonly score: number;
  readonly note: string | null;
}

export const MIN_SCORE = 1;
export const MAX_SCORE = 100;

/** A drink at the top of a ranking, on a card of the pool. */
export interface TopDrink {
  readonly drink: Drink;
  readonly position: number;
  readonly score: number;
}

export type PoolKind = 'Similar' | 'Different' | 'Event';

/** A profile, or (kind "Event", about one card in ten) an upcoming public event near the user. */
export interface PoolCard {
  /** Null on an event card. */
  readonly profile: Profile | null;
  readonly event?: WineEvent | null;
  readonly top: readonly TopDrink[];
  /** Cosine of the two taste cards (of the organizer's, on an event card), 0-100. */
  readonly affinity: number;
  readonly kind: PoolKind;
}

export interface PoolPage {
  readonly items: readonly PoolCard[];
}

export interface PoolSettings {
  readonly countryCode: string | null;
  readonly cityOsmId: string | null;
  readonly cityName: string | null;
  readonly minAge: number;
  readonly maxAge: number;
  /** Empty: everyone. */
  readonly genders: readonly Gender[];
  readonly similarPercent: number;
  /** Never saved: the values come from the profile. */
  readonly isDefault: boolean;
}

export type SavePoolSettingsRequest = Omit<PoolSettings, 'isDefault'>;

export interface ReceivedLike {
  readonly profile: Profile;
  readonly top: readonly TopDrink[];
  readonly likedAt: string;
}

export const MIN_AGE = 18;
export const MAX_AGE = 120;
/** Below this many drinks a user does not appear in the pool of the others. */
export const MIN_DRINKS_TO_APPEAR = 3;
