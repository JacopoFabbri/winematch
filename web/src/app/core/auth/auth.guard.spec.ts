import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { authGuard } from './auth.guard';
import { AuthService } from './auth.service';

describe('authGuard', () => {
  const authenticated = signal(false);
  const hasAccess = signal(false);

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { isAuthenticated: authenticated, hasAccess } }],
    });
  });

  function run(url: string): boolean | UrlTree {
    return TestBed.runInInjectionContext(
      () => authGuard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot) as boolean | UrlTree,
    );
  }

  it('lets users with access through', () => {
    authenticated.set(true);
    hasAccess.set(true);

    expect(run('/')).toBe(true);
  });

  it('sends accounts without the WineMatch role to the no access page', () => {
    authenticated.set(true);
    hasAccess.set(false);

    const result = run('/profile');

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/no-access');
  });

  it('redirects anonymous users to login with the return url', () => {
    authenticated.set(false);

    const result = run('/profile');

    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/login?returnUrl=%2Fprofile');
  });
});
