import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';
import { ProfilesApi } from '../../core/api/profiles.api';
import { SocialApi } from '../../core/api/social.api';
import { CommentPage, Post as PostModel, PostComment } from '../../core/api/social.models';
import { testPost } from '../../core/social/test-posts';
import { Post } from './post';

function comment(id: string, canDelete: boolean): PostComment {
  return { id, author: { userId: 'b', displayName: 'Bruno', avatarUrl: null }, text: `Commento ${id}`, createdAt: '2026-12-01T10:00:00Z', canDelete };
}

class FakeSocialApi {
  deleted: string[] = [];

  untagged: string[] = [];
  /** The viewer does not follow the author: only the tag opens the post. */
  onlyByTag = false;

  post(): Promise<PostModel> {
    if (this.onlyByTag && this.untagged.length > 0) {
      return Promise.reject(new Error('404'));
    }
    const tagged = this.untagged.length > 0 ? [] : [{ userId: 'me', displayName: 'Io', avatarUrl: null }];
    return Promise.resolve(testPost('p1', { commentCount: 2, tagged }));
  }

  untag(postId: string): Promise<void> {
    this.untagged.push(postId);
    return Promise.resolve();
  }

  comments(): Promise<CommentPage> {
    return Promise.resolve({ items: [comment('c1', true), comment('c2', false)], page: 1, pageSize: 20, total: 2 });
  }

  deleteComment(_postId: string, commentId: string): Promise<void> {
    this.deleted.push(commentId);
    return Promise.resolve();
  }
}

class FakeProfilesApi {
  added: { drinkId: string; score: number }[] = [];

  add(drinkId: string, score: { score: number }): Promise<unknown> {
    this.added.push({ drinkId, score: score.score });
    return Promise.resolve({});
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

const AUTH = { provide: AuthService, useValue: { user: signal({ userId: 'me' }) } };

describe('Post', () => {
  for (const onlyByTag of [false, true]) {
    it(`a tagged user takes themselves off the post${onlyByTag ? ' and leaves a page they can no longer see' : ''}`, async () => {
      const social = new FakeSocialApi();
      social.onlyByTag = onlyByTag;
      TestBed.configureTestingModule({
        providers: [provideRouter([]), { provide: SocialApi, useValue: social }, { provide: ProfilesApi, useValue: new FakeProfilesApi() }, AUTH],
      });
      const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
      const fixture = TestBed.createComponent(Post);
      fixture.componentRef.setInput('postId', 'p1');
      fixture.detectChanges();
      await settle();
      fixture.detectChanges();
      const element = fixture.nativeElement as HTMLElement;
      const button = () => [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Togliti dal post'));

      button()!.click();
      await settle();
      fixture.detectChanges();

      expect(social.untagged).toEqual(['p1']);
      if (onlyByTag) {
        expect(navigate).toHaveBeenCalledWith('/feed');
      } else {
        expect(button()).toBeUndefined();
        expect(element.textContent).toContain('Non sei più nel post.');
      }
    });
  }

  it('shows the comments, deletes the allowed one and adds the drink to the card with the post score', async () => {
    const social = new FakeSocialApi();
    const profiles = new FakeProfilesApi();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SocialApi, useValue: social }, { provide: ProfilesApi, useValue: profiles }, AUTH],
    });
    const fixture = TestBed.createComponent(Post);
    fixture.componentRef.setInput('postId', 'p1');
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Commento c1');
    const deletes = [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Elimina');
    expect(deletes.length).toBe(1);
    deletes[0].click();
    await settle();
    fixture.detectChanges();
    expect(social.deleted).toEqual(['c1']);
    expect(element.textContent).not.toContain('Commento c1');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.includes('Aggiungi alla mia scheda'))?.click();
    await settle();
    fixture.detectChanges();
    expect(profiles.added).toEqual([{ drinkId: 'drink-p1', score: 92 }]);
    expect(element.textContent).toContain('Barolo p1 è nella tua scheda.');
  });
});
