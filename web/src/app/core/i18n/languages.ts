import { DOCUMENT, Location } from '@angular/common';
import { inject, Injectable, isDevMode, LOCALE_ID } from '@angular/core';

export interface Language {
  /** Locale code and prefix of the build that speaks it (/en/, /fr/, …). */
  readonly code: string;
  /** The name of the language in that language: it is how a reader recognises their own. */
  readonly label: string;
}

/** The languages of the site; Italian is the source, the others are translations (src/locale). */
export const LANGUAGES: readonly Language[] = [
  { code: 'it', label: 'Italiano' },
  { code: 'en', label: 'English' },
  { code: 'fr', label: 'Français' },
  { code: 'de', label: 'Deutsch' },
  { code: 'es', label: 'Español' },
];

/** Read by the web server (deploy/Caddyfile) to choose the language of an address without a prefix. */
export const LANGUAGE_COOKIE = 'wm-lang';

const ONE_YEAR_SECONDS = 365 * 24 * 60 * 60;

/**
 * Each language is a separate build under its own prefix: changing language loads the same page from the other build
 * and remembers the choice in a cookie, so the addresses without a prefix (after the login) open in it too.
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly document = inject(DOCUMENT);
  private readonly location = inject(Location);

  readonly current = inject(LOCALE_ID).slice(0, 2);

  /** The development server runs only the source language: switching there would lead nowhere. */
  readonly canSwitch = !isDevMode();

  switchTo(code: string): void {
    this.document.cookie = `${LANGUAGE_COOKIE}=${code}; path=/; max-age=${ONE_YEAR_SECONDS}; SameSite=Lax`;
    this.document.location.href = `/${code}${this.location.path()}`;
  }
}
