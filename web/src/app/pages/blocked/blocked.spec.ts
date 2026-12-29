import { TestBed } from '@angular/core/testing';
import { ModerationApi } from '../../core/api/moderation.api';
import { FollowPage } from '../../core/api/social.models';
import { Blocked } from './blocked';

class FakeModerationApi {
  unblocked: string[] = [];

  blocked(): Promise<FollowPage> {
    return Promise.resolve({ items: [{ userId: 'u2', displayName: 'Bruno', since: '2026-12-01T10:00:00Z' }], page: 1, pageSize: 20, total: 1 });
  }

  unblock(userId: string): Promise<void> {
    this.unblocked.push(userId);
    return Promise.resolve();
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('Blocked', () => {
  it('lists the blocked users and unblocks one', async () => {
    const api = new FakeModerationApi();
    TestBed.configureTestingModule({ providers: [{ provide: ModerationApi, useValue: api }] });
    const fixture = TestBed.createComponent(Blocked);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Bruno');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Sblocca')!.click();
    await settle();
    fixture.detectChanges();

    expect(api.unblocked).toEqual(['u2']);
    expect(element.textContent).toContain('Non hai bloccato nessuno.');
  });
});
