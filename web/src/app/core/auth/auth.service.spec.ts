import { DOCUMENT } from '@angular/common';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideLocationMocks } from '@angular/common/testing';
import { TestBed } from '@angular/core/testing';
import { ADMIN_ROLE, CurrentUser } from './auth.models';
import { AuthService } from './auth.service';

const ADMIN: CurrentUser = {
  authenticated: true,
  hasAccess: true,
  suspended: false,
  userId: 'u1',
  username: 'prova',
  displayName: null,
  email: 'prova@example.test',
  roles: [ADMIN_ROLE],
};

describe('AuthService', () => {
  let service: AuthService;
  let controller: HttpTestingController;
  let location: { href: string };

  beforeEach(() => {
    location = { href: '' };
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideLocationMocks(),
        { provide: DOCUMENT, useValue: { location } },
      ],
    });
    service = TestBed.inject(AuthService);
    controller = TestBed.inject(HttpTestingController);
  });

  afterEach(() => controller.verify());

  it('loads the session from auth/me', async () => {
    const loading = service.load();
    controller.expectOne('/api/v1/auth/me').flush(ADMIN);
    await loading;

    expect(service.isAuthenticated()).toBe(true);
    expect(service.hasAccess()).toBe(true);
    expect(service.isAdmin()).toBe(true);
    expect(service.displayName()).toBe('prova');
  });

  it('starts anonymous when the gateway is unreachable', async () => {
    const loading = service.load();
    controller.expectOne('/api/v1/auth/me').flush(null, { status: 503, statusText: 'Unavailable' });
    await loading;

    expect(service.isAuthenticated()).toBe(false);
    expect(service.hasAccess()).toBe(false);
  });

  it('has no access when the account lacks the WineMatch role', async () => {
    const loading = service.load();
    controller.expectOne('/api/v1/auth/me').flush({ ...ADMIN, hasAccess: false, roles: [] });
    await loading;

    expect(service.isAuthenticated()).toBe(true);
    expect(service.hasAccess()).toBe(false);
  });

  it('navigates to the gateway login with an encoded return url', () => {
    service.login('/profile?tab=wine');

    expect(location.href).toBe('/api/v1/auth/login?returnUrl=%2Fprofile%3Ftab%3Dwine');
  });

  it('asks Keycloak for the registration page', () => {
    service.register('/');

    expect(location.href).toBe('/api/v1/auth/login?returnUrl=%2F&register=true');
  });

  it('logs out and navigates to the Keycloak end-session url', async () => {
    const loading = service.load();
    controller.expectOne('/api/v1/auth/me').flush(ADMIN);
    await loading;

    const logout = service.logout();
    controller.expectOne('/api/v1/auth/logout').flush({ logoutUrl: 'https://idp.test/logout?x=1' });
    await logout;

    expect(service.isAuthenticated()).toBe(false);
    expect(location.href).toBe('https://idp.test/logout?x=1');
  });
});
