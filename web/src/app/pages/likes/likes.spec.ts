import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Page, ReceivedLike } from '../../core/api/api.models';
import { PoolApi } from '../../core/api/pool.api';
import { testProfile } from '../../core/test-data';
import { Likes } from './likes';

function like(userId: string): ReceivedLike {
  return { profile: testProfile(userId), top: [], likedAt: '2026-12-01T10:00:00Z' };
}

class FakePoolApi {
  readonly pages: Page<ReceivedLike>[] = [
    { items: [like('a'), like('b')], page: 1, pageSize: 2, total: 3 },
    { items: [like('c')], page: 2, pageSize: 2, total: 3 },
  ];

  received(page: number): Promise<Page<ReceivedLike>> {
    return Promise.resolve(this.pages[page - 1]);
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('Likes', () => {
  it('lists who liked the card and loads the next page', async () => {
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: PoolApi, useValue: new FakePoolApi() }] });
    const fixture = TestBed.createComponent(Likes);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('User a');
    expect(element.textContent).toContain('User b');
    expect(element.textContent).toContain('Il 1 dic 2026');

    const more = [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Carica altri'));
    more?.click();
    await settle();
    fixture.detectChanges();

    expect(element.textContent).toContain('User c');
    expect([...element.querySelectorAll('button')].some((b) => b.textContent?.includes('Carica altri'))).toBe(false);
  });
});
