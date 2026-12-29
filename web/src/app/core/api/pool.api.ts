import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { Page, PoolPage, PoolSettings, ReceivedLike, SavePoolSettingsRequest } from './api.models';

const POOL = '/api/v1/pool';
const LIKES = '/api/v1/likes';

/** The pool of the signed-in user, its filters, and the likes to taste cards. */
@Injectable({ providedIn: 'root' })
export class PoolApi {
  private readonly http = inject(HttpClient);

  next(limit: number): Promise<PoolPage> {
    return firstValueFrom(this.http.get<PoolPage>(POOL, { params: { limit } }));
  }

  /** Profiles and events that should not come back in the pool. */
  markSeen(userIds: readonly string[], eventIds: readonly string[] = []): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${POOL}/seen`, { userIds, eventIds }));
  }

  settings(): Promise<PoolSettings> {
    return firstValueFrom(this.http.get<PoolSettings>(`${POOL}/settings`));
  }

  saveSettings(request: SavePoolSettingsRequest): Promise<PoolSettings> {
    return firstValueFrom(this.http.put<PoolSettings>(`${POOL}/settings`, request));
  }

  like(userId: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${LIKES}/${encodeURIComponent(userId)}`, null));
  }

  unlike(userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${LIKES}/${encodeURIComponent(userId)}`));
  }

  received(page: number): Promise<Page<ReceivedLike>> {
    return firstValueFrom(this.http.get<Page<ReceivedLike>>(`${LIKES}/received`, { params: { page } }));
  }
}
