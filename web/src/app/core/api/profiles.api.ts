import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { DrinkCategory, Page, Place, Profile, SaveProfileRequest, TasteEntry, TasteScore } from './api.models';

const PROFILES = '/api/v1/profiles';
const MY_CARD = `${PROFILES}/me/card`;

/** Profiles and taste cards: `me` is the signed-in user. */
@Injectable({ providedIn: 'root' })
export class ProfilesApi {
  private readonly http = inject(HttpClient);

  get(userId: string): Promise<Profile> {
    return firstValueFrom(this.http.get<Profile>(`${PROFILES}/${encodeURIComponent(userId)}`));
  }

  save(request: SaveProfileRequest): Promise<Profile> {
    return firstValueFrom(this.http.put<Profile>(`${PROFILES}/me`, request));
  }

  card(userId: string, category: DrinkCategory, page = 1): Promise<Page<TasteEntry>> {
    return firstValueFrom(
      this.http.get<Page<TasteEntry>>(`${PROFILES}/${encodeURIComponent(userId)}/card`, { params: { category, page } }),
    );
  }

  add(drinkId: string, score: TasteScore): Promise<TasteEntry> {
    return firstValueFrom(this.http.post<TasteEntry>(MY_CARD, { drinkId, ...score, position: null }));
  }

  update(drinkId: string, score: TasteScore): Promise<TasteEntry> {
    return firstValueFrom(this.http.put<TasteEntry>(`${MY_CARD}/${drinkId}`, score));
  }

  move(drinkId: string, position: number): Promise<TasteEntry> {
    return firstValueFrom(this.http.post<TasteEntry>(`${MY_CARD}/${drinkId}/move`, { position }));
  }

  remove(drinkId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${MY_CARD}/${drinkId}`));
  }

  saveVintage(drinkId: string, year: number, score: TasteScore): Promise<TasteEntry> {
    return firstValueFrom(this.http.put<TasteEntry>(`${MY_CARD}/${drinkId}/vintages/${year}`, score));
  }

  removeVintage(drinkId: string, year: number): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${MY_CARD}/${drinkId}/vintages/${year}`));
  }

  searchCities(text: string, lang: string): Promise<Place[]> {
    return firstValueFrom(this.http.get<Place[]>('/api/v1/places/cities', { params: { q: text, lang } }));
  }
}
