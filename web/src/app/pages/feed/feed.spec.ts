import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { SocialApi } from '../../core/api/social.api';
import { PostCursor, PostLikeState, PostPage } from '../../core/api/social.models';
import { testPost } from '../../core/social/test-posts';
import { Feed } from './feed';

class FakeSocialApi {
  readonly cursors: (PostCursor | null)[] = [];
  liked: string[] = [];

  feed(before: PostCursor | null): Promise<PostPage> {
    this.cursors.push(before);
    return Promise.resolve(
      before ? { items: [testPost('c')], next: null } : { items: [testPost('a'), testPost('b')], next: { at: '2026-12-01T09:00:00Z', id: 'b' } },
    );
  }

  like(postId: string): Promise<PostLikeState> {
    this.liked.push(postId);
    return Promise.resolve({ liked: true, likeCount: 2 });
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('Feed', () => {
  it('shows the posts, loads the next page with the cursor and likes a post', async () => {
    const api = new FakeSocialApi();
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: SocialApi, useValue: api }] });
    const fixture = TestBed.createComponent(Feed);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Barolo a');
    expect(element.textContent).toContain('Enoteca, Bologna');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Carica altri'))?.click();
    await settle();
    fixture.detectChanges();
    expect(api.cursors).toEqual([null, { at: '2026-12-01T09:00:00Z', id: 'b' }]);
    expect(element.textContent).toContain('Barolo c');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Mi piace (1)'))?.click();
    await settle();
    fixture.detectChanges();
    expect(api.liked).toEqual(['a']);
    expect(element.textContent).toContain('Togli il mi piace (2)');
  });
});
