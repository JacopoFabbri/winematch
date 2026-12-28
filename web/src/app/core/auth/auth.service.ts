import { DOCUMENT, Location } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { ADMIN_ROLE, ANONYMOUS_USER, CurrentUser, LogoutResult } from './auth.models';

const AUTH_API = '/api/v1/auth';

/**
 * Session state of the BFF: the browser only holds the gateway's HttpOnly cookie, so the current user is always read
 * from `auth/me` and never decoded from a token.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly document = inject(DOCUMENT);
  private readonly location = inject(Location);

  readonly user = signal<CurrentUser>(ANONYMOUS_USER);
  readonly isAuthenticated = computed(() => this.user().authenticated);
  /** Signed in with a WineMatch role: only then the app is usable (the gateway answers `ACCOUNT_NO_ACCESS` otherwise). */
  readonly hasAccess = computed(() => this.user().authenticated && this.user().hasAccess);
  readonly isAdmin = computed(() => this.user().roles.includes(ADMIN_ROLE));
  readonly displayName = computed(() => this.user().displayName ?? this.user().username ?? '');

  async load(): Promise<void> {
    try {
      this.user.set(await firstValueFrom(this.http.get<CurrentUser>(`${AUTH_API}/me`)));
    } catch {
      // Gateway unreachable: the app starts as anonymous and the login page is shown.
      this.user.set(ANONYMOUS_USER);
    }
  }

  /** Full navigation (not fetch): the gateway redirects to Keycloak and back to `returnUrl`, in the current language. */
  login(returnUrl = '/'): void {
    this.document.location.href = `${AUTH_API}/login?returnUrl=${encodeURIComponent(this.inThisLanguage(returnUrl))}`;
  }

  /** Like `login`, but Keycloak opens its registration page. */
  register(returnUrl = '/'): void {
    this.document.location.href = `${AUTH_API}/login?returnUrl=${encodeURIComponent(this.inThisLanguage(returnUrl))}&register=true`;
  }

  /** Closes the gateway session, then lets Keycloak close its own and redirect back. */
  async logout(): Promise<void> {
    const result = await firstValueFrom(this.http.post<LogoutResult>(`${AUTH_API}/logout`, null));
    this.user.set(ANONYMOUS_USER);
    this.document.location.href = result.logoutUrl;
  }

  /** Each language is served under its own prefix (/en/, /fr/, …): the address after the login keeps it. */
  private inThisLanguage(url: string): string {
    return this.location.prepareExternalUrl(url);
  }
}
