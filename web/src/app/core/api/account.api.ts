import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { AgeDeclaration, AgeVerificationResult } from './moderation.models';

/** The account itself: the 18+ self-declaration that opens the app, and the deletion of everything (GDPR). */
@Injectable({ providedIn: 'root' })
export class AccountApi {
  private readonly http = inject(HttpClient);

  /** The birth date (yyyy-mm-dd) and the ticked "I am an adult" box. */
  declareAge(birthDate: string | null, adult: boolean): Promise<AgeVerificationResult> {
    return firstValueFrom(this.http.post<AgeVerificationResult>('/api/v1/age-verification/declaration', { birthDate, adult }));
  }

  /** The declaration made, or null when there is none (accounts created by an admin). */
  async ageDeclaration(): Promise<AgeDeclaration | null> {
    try {
      return await firstValueFrom(this.http.get<AgeDeclaration>('/api/v1/age-verification/declaration'));
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 404) {
        return null;
      }
      throw error;
    }
  }

  /** Deletes the account and all its data; the session is closed by the server. */
  delete(): Promise<void> {
    return firstValueFrom(this.http.post<void>('/api/v1/account/delete', { confirm: true }));
  }
}
