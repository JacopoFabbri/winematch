import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { ProfilesApi } from '../../core/api/profiles.api';
import { Profile } from './profile';

class FakeProfilesApi {
  requested: string[] = [];

  get(userId: string): Promise<never> {
    this.requested.push(userId);
    return Promise.reject(new Error('not needed'));
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('Profile', () => {
  // Regression: with withComponentInputBinding the home route (no :userId) set the input to undefined, and the page
  // asked the gateway for the profile "undefined" (404 PROFILE_NOT_FOUND) instead of the own one.
  it('asks for the own profile on the home route and for the given user on profile/:userId', async () => {
    const api = new FakeProfilesApi();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter(
          [
            { path: '', component: Profile },
            { path: 'profile/:userId', component: Profile },
          ],
          withComponentInputBinding(),
        ),
        { provide: ProfilesApi, useValue: api },
      ],
    });
    const harness = await RouterTestingHarness.create();

    await harness.navigateByUrl('/');
    await settle();
    await harness.navigateByUrl('/profile/u2');
    await settle();

    expect(api.requested).toEqual(['me', 'u2']);
  });
});
