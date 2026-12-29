import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, withComponentInputBinding } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { CdkDragDrop, CdkDropList } from '@angular/cdk/drag-drop';
import { By } from '@angular/platform-browser';
import { TasteEntry } from '../../core/api/api.models';
import { EventsApi } from '../../core/api/events.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { SocialApi } from '../../core/api/social.api';
import { testDrink, testProfile } from '../../core/test-data';
import { Profile } from './profile';

class FakeProfilesApi {
  requested: string[] = [];

  get(userId: string): Promise<never> {
    this.requested.push(userId);
    return Promise.reject(new Error('not needed'));
  }
}

/** The own profile with a ranking of three wines; move() reorders it like the server. */
class FakeOwnCard {
  moves: { drinkId: string; position: number }[] = [];
  entries: TasteEntry[] = ['a', 'b', 'c'].map((id, index) => ({
    drink: { ...testDrink(id), name: `Vino ${id}` },
    position: index + 1,
    score: 80,
    note: null,
    vintages: [],
  }));

  get(userId: string): Promise<unknown> {
    return Promise.resolve(testProfile(userId, { isMe: true }));
  }

  card(): Promise<unknown> {
    return Promise.resolve({ items: this.entries, page: 1, pageSize: 20, total: this.entries.length });
  }

  move(drinkId: string, position: number): Promise<unknown> {
    this.moves.push({ drinkId, position });
    const entry = this.entries.find((e) => e.drink.id === drinkId)!;
    const rest = this.entries.filter((e) => e !== entry);
    rest.splice(position - 1, 0, entry);
    this.entries = rest.map((e, index) => ({ ...e, position: index + 1 }));
    return Promise.resolve(entry);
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

  it('moves a drink of the own ranking to the position of the entry it is dropped on', async () => {
    const api = new FakeOwnCard();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        provideRouter([{ path: '', component: Profile }], withComponentInputBinding()),
        { provide: ProfilesApi, useValue: api },
        { provide: SocialApi, useValue: { posts: () => Promise.resolve({ items: [], next: null }) } },
        { provide: EventsApi, useValue: { byProfile: () => Promise.resolve({ items: [], page: 1, pageSize: 20, total: 0 }) } },
      ],
    });
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/');
    await settle();
    harness.detectChanges();
    const names = (): string[] =>
      [...harness.routeNativeElement!.querySelectorAll('ol.ranking > li')].map((li) => (li.textContent ?? '').match(/Vino \w/)![0]);
    expect(names()).toEqual(['Vino a', 'Vino b', 'Vino c']);
    expect(harness.routeNativeElement!.querySelectorAll('ol.ranking ui-sortable-handle').length).toBe(3);

    const list = harness.fixture.debugElement.query(By.directive(CdkDropList)).injector.get(CdkDropList);
    list.dropped.emit({ previousIndex: 2, currentIndex: 0 } as CdkDragDrop<unknown>);
    await settle();
    await settle();
    harness.detectChanges();

    expect(api.moves).toEqual([{ drinkId: 'c', position: 1 }]);
    expect(names()).toEqual(['Vino c', 'Vino a', 'Vino b']);
  });
});
