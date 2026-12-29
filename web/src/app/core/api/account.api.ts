import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AgeVerificationStart } from './moderation.models';

/** The account itself: the 18+ check that opens the app, and the deletion of everything (GDPR). */
@Injectable({ providedIn: 'root' })
export class AccountApi {
  private readonly http = inject(HttpClient);

  startAgeVerification(): Promise<AgeVerificationStart> {
    return firstValueFrom(this.http.post<AgeVerificationStart>('/api/v1/age-verification', null));
  }

  /** Deletes the account and all its data; the session is closed by the server. */
  delete(): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/v1/account/delete', { confirm: true }));
  }
}
