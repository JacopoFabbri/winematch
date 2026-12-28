import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SocialApi } from '../../core/api/social.api';
import { FollowList, FollowPage } from '../../core/api/social.models';
import { UnreadCounts } from '../../core/live/unread-counts';
import { Follows } from './follows';

class FakeSocialApi {
  accepted: string[] = [];

  list(list: FollowList): Promise<FollowPage> {
    const items = list === 'requests' ? [{ userId: 'u1', displayName: 'Anna', since: '2026-12-01T10:00:00Z' }] : [];
    return Promise.resolve({ items, page: 1, pageSize: 20, total: items.length });
  }

  accept(userId: string): Promise<void> {
    this.accepted.push(userId);
    return Promise.resolve();
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('Follows', () => {
  it('accepts a request and removes it from the list', async () => {
    const api = new FakeSocialApi();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SocialApi, useValue: api }, { provide: UnreadCounts, useValue: { refresh: () => Promise.resolve() } }],
    });
    const fixture = TestBed.createComponent(Follows);
    fixture.componentRef.setInput('list', 'requests');
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Anna');
    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Accetta'))?.click();
    await settle();
    fixture.detectChanges();

    expect(api.accepted).toEqual(['u1']);
    expect(element.textContent).toContain('Nessuna richiesta in attesa.');
  });
});
