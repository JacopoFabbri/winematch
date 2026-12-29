import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { ApplicationConfig, inject, provideAppInitializer, provideBrowserGlobalErrorListeners } from '@angular/core';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { provideUiKit } from '@jacopofabbri/ui-kit';

import { routes } from './app.routes';
import { AuthService } from './core/auth/auth.service';
import { csrfInterceptor } from './core/http/csrf.interceptor';
import { THEME_COLORS } from './core/theme/palette';
import { UI_LABELS } from './core/ui-labels';

/** Icons the library does not have (24×24 outline paths, like the library's). */
const APP_ICONS = {
  bell: 'M6 16v-5a6 6 0 0 1 12 0v5l2 2H4z|M10 21a2 2 0 0 0 4 0',
  glass: 'M7 3h10l-1 7a4 4 0 0 1-8 0z|M12 14v6|M8 21h8',
  camera: 'M4 8h3l2-3h6l2 3h3v11H4z|M12 10a3.5 3.5 0 1 0 0 7a3.5 3.5 0 1 0 0-7z',
  chat: 'M4 5h16v11H9l-5 4z',
  heart: 'M12 20s-7-4.5-7-10a4 4 0 0 1 7-2.6A4 4 0 0 1 19 10c0 5.5-7 10-7 10z',
  calendar: 'M4 6h16v14H4z|M4 10h16|M8 3v4|M16 3v4',
};

/** Same key as public/theme-init.js, which applies the theme before Angular starts. */
const THEME_STORAGE_KEY = 'wm-theme';

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideHttpClient(withInterceptors([csrfInterceptor])),
    // The session is known before the first navigation, so the guards can decide synchronously.
    provideAppInitializer(() => inject(AuthService).load()),
    // Route parameters arrive as component inputs (`userId` of the profile page).
    provideRouter(routes, withComponentInputBinding()),
    // Component library: texts in the language of the build, the theme key of index.html, the browser bar colours.
    provideUiKit({ labels: UI_LABELS, themeStorageKey: THEME_STORAGE_KEY, themeColors: THEME_COLORS, icons: APP_ICONS }),
  ],
};
