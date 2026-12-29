import { inject, Injectable, LOCALE_ID } from '@angular/core';

/**
 * The language of the page. Each language is a separate build under its own prefix (/it/, /en/, …); the web server
 * (deploy/Caddyfile) sends an address without a prefix to the first language of the browser that the site speaks,
 * else to Italian. There is no switch in the page: the browser's language decides.
 */
@Injectable({ providedIn: 'root' })
export class LanguageService {
  readonly current = inject(LOCALE_ID).slice(0, 2);
}
