import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { PostCard } from '../../components/post-card/post-card';
import { SocialApi } from '../../core/api/social.api';
import { Post, PostCursor } from '../../core/api/social.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { PostLikes } from '../../core/social/post-likes';

/** The posts of the people you follow, yours and those you are tagged in, newest first. */
@Component({
  selector: 'app-feed',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiSkeleton, PostCard],
  templateUrl: './feed.html',
  styleUrl: './feed.scss',
})
export class Feed implements OnInit {
  private readonly api = inject(SocialApi);
  private readonly likes = inject(PostLikes);

  protected readonly posts = signal<readonly Post[]>([]);
  protected readonly next = signal<PostCursor | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => this.next() !== null);

  async ngOnInit(): Promise<void> {
    await this.fetch(null);
    this.loading.set(false);
  }

  protected async loadMore(): Promise<void> {
    await this.fetch(this.next());
  }

  protected async toggleLike(post: Post): Promise<void> {
    this.busy.set(post.id);
    this.error.set(null);
    try {
      const updated = await this.likes.toggle(post);
      this.posts.update((list) => list.map((p) => (p.id === updated.id ? updated : p)));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(null);
    }
  }

  private async fetch(before: PostCursor | null): Promise<void> {
    this.error.set(null);
    try {
      const page = await this.api.feed(before);
      this.posts.update((list) => (before ? [...list, ...page.items] : page.items));
      this.next.set(page.next);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
