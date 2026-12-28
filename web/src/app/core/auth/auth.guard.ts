import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/**
 * Sends anonymous users to the login page, remembering where they wanted to go, and accounts without the WineMatch
 * role (age check not done) to the "no access" page.
 */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  if (!auth.isAuthenticated()) {
    return inject(Router).createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
  }

  return auth.hasAccess() ? true : inject(Router).createUrlTree(['/no-access']);
};

/** Admin pages: the gateway checks the role anyway, this only keeps the others out of an empty page. */
export const adminGuard: CanActivateFn = () => {
  return inject(AuthService).isAdmin() ? true : inject(Router).createUrlTree(['/']);
};
