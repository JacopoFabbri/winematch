import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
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

  post(): Promise<PostModel> {
    return Promise.resolve(testPost('p1', { commentCount: 2 }));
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

describe('Post', () => {
  it('shows the comments, deletes the allowed one and adds the drink to the card with the post score', async () => {
    const social = new FakeSocialApi();
    const profiles = new FakeProfilesApi();
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: SocialApi, useValue: social }, { provide: ProfilesApi, useValue: profiles }],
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
