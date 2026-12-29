import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Page, PoolPage, PoolSettings, Profile, ReceivedLike, SavePoolSettingsRequest } from '../../core/api/api.models';
import { PoolApi } from '../../core/api/pool.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { testCard, testEvent, testProfile } from '../../core/test-data';
import { Pool } from './pool';

const SETTINGS: PoolSettings = {
  countryCode: 'IT',
  cityOsmId: null,
  cityName: null,
  minAge: 20,
  maxAge: 40,
  genders: [],
  similarPercent: 70,
  isDefault: true,
};

class FakePoolApi {
  pages: PoolPage[] = [];
  readonly liked: string[] = [];
  readonly seen: string[] = [];
  readonly seenEvents: string[] = [];
  calls = 0;

  next(): Promise<PoolPage> {
    this.calls++;
    return Promise.resolve(this.pages.shift() ?? { items: [] });
  }
  markSeen(userIds: readonly string[], eventIds: readonly string[] = []): Promise<void> {
    this.seen.push(...userIds);
    this.seenEvents.push(...eventIds);
    return Promise.resolve();
  }
  like(userId: string): Promise<void> {
    this.liked.push(userId);
    return Promise.resolve();
  }
  settings(): Promise<PoolSettings> {
    return Promise.resolve(SETTINGS);
  }
  saveSettings(request: SavePoolSettingsRequest): Promise<PoolSettings> {
    return Promise.resolve({ ...request, isDefault: false });
  }
  received(): Promise<Page<ReceivedLike>> {
    return Promise.resolve({ items: [], page: 1, pageSize: 20, total: 0 });
  }
}

class FakeProfilesApi {
  me: Profile = testProfile('me', { isMe: true });
  get(): Promise<Profile> {
    return Promise.resolve(this.me);
  }
}

async function create(pool: FakePoolApi, profiles = new FakeProfilesApi()) {
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: PoolApi, useValue: pool }, { provide: ProfilesApi, useValue: profiles }],
  });
  const fixture = TestBed.createComponent(Pool);
  fixture.detectChanges();
  await settle();
  fixture.detectChanges();
  return fixture;
}

/** The fakes resolve at once: a macrotask lets every awaited promise of ngOnInit run. */
function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

function textOf(fixture: { nativeElement: unknown }): string {
  return (fixture.nativeElement as HTMLElement).textContent ?? '';
}

type Swipeable = { onSwiped(direction: 'left' | 'right'): Promise<void> };

describe('Pool', () => {
  it('shows an event card among the profiles, and either swipe marks the event seen without a like', async () => {
    const pool = new FakePoolApi();
    pool.pages = [{ items: [{ profile: null, top: [], affinity: 40, kind: 'Event', event: testEvent('e1') }, testCard('a')] }];
    const fixture = await create(pool);

    expect(textOf(fixture)).toContain('Event e1');
    expect(textOf(fixture)).toContain('Un evento vicino a te');
    await (fixture.componentInstance as unknown as Swipeable).onSwiped('right');
    fixture.detectChanges();

    expect(pool.seenEvents).toEqual(['e1']);
    expect(pool.liked).toEqual([]);
    expect(textOf(fixture)).toContain('User a');
  });

  it('shows the first card and the filters in use', async () => {
    const pool = new FakePoolApi();
    pool.pages = [{ items: [testCard('a'), testCard('b', 'Different')] }];
    const fixture = await create(pool);

    const text = textOf(fixture);
    expect(text).toContain('User a');
    expect(text).toContain('Simile a te');
    expect(text).toContain('20-40 anni');
    expect(text).toContain('Tutti i generi');
  });

  it('likes on the right, marks seen on the left, and moves to the next card', async () => {
    const pool = new FakePoolApi();
    pool.pages = [{ items: [testCard('a'), testCard('b'), testCard('c'), testCard('d')] }];
    const fixture = await create(pool);
    const page = fixture.componentInstance as unknown as Swipeable;

    await page.onSwiped('right');
    await page.onSwiped('left');
    fixture.detectChanges();

    expect(pool.liked).toEqual(['a']);
    expect(pool.seen).toEqual(['b']);
    expect(textOf(fixture)).toContain('User c');
  });

  it('asks for more cards when few are left, skipping the ones already queued', async () => {
    const pool = new FakePoolApi();
    const full = Array.from({ length: 10 }, (_, i) => testCard(`u${i}`));
    pool.pages = [{ items: full }, { items: [testCard('u9'), testCard('new')] }];
    const fixture = await create(pool);
    const page = fixture.componentInstance as unknown as Swipeable;

    for (let i = 0; i < 8; i++) {
      await page.onSwiped('left');
    }
    fixture.detectChanges();

    expect(pool.calls).toBe(2);
    await page.onSwiped('left');
    await page.onSwiped('left');
    fixture.detectChanges();
    expect(textOf(fixture)).toContain('User new');
  });

  it('says the user is hidden with fewer than three drinks, and when nothing is left', async () => {
    const profiles = new FakeProfilesApi();
    profiles.me = testProfile('me', { isMe: true, card: { wine: 1, beer: 1, amaro: 0 } });
    const fixture = await create(new FakePoolApi(), profiles);

    const text = textOf(fixture);
    expect(text).toContain('gli altri non ti vedono nella pool');
    expect(text).toContain('Nessun profilo nuovo con questi filtri.');
  });
});
