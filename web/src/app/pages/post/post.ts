import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { UiAlert, UiAvatar, UiButton, UiCard, UiField, UiInput, UiPage, UiSkeleton } from '@jacopofabbri/ui-kit';
import { PostCard } from '../../components/post-card/post-card';
import { ReportDialog } from '../../components/report-dialog/report-dialog';
import { ReportSubject } from '../../core/api/moderation.models';
import { ProfilesApi } from '../../core/api/profiles.api';
import { SocialApi } from '../../core/api/social.api';
import { COMMENT_TEXT_MAX, Post as PostModel, PostComment } from '../../core/api/social.models';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { PostLikes } from '../../core/social/post-likes';

const DEFAULT_SCORE = 70;

/** One post with its comments: like, comment, delete, and "add to my card" for the drink of the post. */
@Component({
  selector: 'app-post',
  imports: [FormsModule, RouterLink, UiPage, UiCard, UiButton, UiAlert, UiAvatar, UiField, UiInput, UiSkeleton, PostCard, ReportDialog],
  templateUrl: './post.html',
  styleUrl: './post.scss',
})
export class Post {
  private readonly api = inject(SocialApi);
  private readonly profiles = inject(ProfilesApi);
  private readonly likes = inject(PostLikes);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium', timeStyle: 'short' });

  readonly postId = input.required<string>();

  protected readonly maxComment = COMMENT_TEXT_MAX;
  protected readonly post = signal<PostModel | null>(null);
  protected readonly comments = signal<readonly PostComment[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly text = signal('');
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly reportOpen = signal(false);
  protected readonly reportSubject = signal<ReportSubject | null>(null);

  protected reportPost(post: PostModel): void {
    this.reportSubject.set({ targetType: 'Post', targetId: post.id });
    this.reportOpen.set(true);
  }

  protected reportComment(comment: PostComment): void {
    const post = this.post();
    if (!post) {
      return;
    }
    this.reportSubject.set({ targetType: 'PostComment', targetId: comment.id, parentId: post.id });
    this.reportOpen.set(true);
  }

  protected onReported(): void {
    this.notice.set($localize`:@@report.sent:Segnalazione inviata: la vedranno i moderatori.`);
  }
  protected readonly hasMore = computed(() => this.comments().length < this.total());

  constructor() {
    effect(() => {
      void this.load(this.postId());
    });
  }

  protected nameOf(comment: PostComment): string {
    return comment.author.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`;
  }

  protected dateOf(comment: PostComment): string {
    return this.dates.format(new Date(comment.createdAt));
  }

  protected async toggleLike(post: PostModel): Promise<void> {
    await this.run(async () => this.post.set(await this.likes.toggle(post)));
  }

  protected async comment(): Promise<void> {
    const post = this.post();
    const text = this.text().trim();
    if (!post || !text) {
      return;
    }
    await this.run(async () => {
      const added = await this.api.addComment(post.id, text);
      this.text.set('');
      this.comments.update((list) => [...list, added]);
      this.total.update((n) => n + 1);
      this.post.set({ ...post, commentCount: post.commentCount + 1 });
    });
  }

  protected async deleteComment(comment: PostComment): Promise<void> {
    const post = this.post();
    if (!post) {
      return;
    }
    await this.run(async () => {
      await this.api.deleteComment(post.id, comment.id);
      this.comments.update((list) => list.filter((c) => c.id !== comment.id));
      this.total.update((n) => n - 1);
      this.post.set({ ...post, commentCount: post.commentCount - 1 });
    });
  }

  protected async loadMore(): Promise<void> {
    await this.run(() => this.fetchComments(this.page() + 1));
  }

  protected async deletePost(): Promise<void> {
    const post = this.post();
    if (!post) {
      return;
    }
    await this.run(async () => {
      await this.api.deletePost(post.id);
      await this.router.navigateByUrl('/feed');
    });
  }

  protected isTagged(post: PostModel): boolean {
    return post.tagged.some((user) => user.userId === this.auth.user().userId);
  }

  /** A tag outlives the follow: who is tagged can leave. Without the tag the post may be out of reach. */
  protected async untag(post: PostModel): Promise<void> {
    await this.run(async () => {
      await this.api.untag(post.id);
      try {
        this.post.set(await this.api.post(post.id));
        this.notice.set($localize`:@@post.untagged:Non sei più nel post.`);
      } catch {
        await this.router.navigateByUrl('/feed');
      }
    });
  }

  /** The drink of the post goes into the own card, with the score of the post (or a default one). */
  protected async addToCard(): Promise<void> {
    const post = this.post();
    if (!post) {
      return;
    }
    await this.run(async () => {
      await this.profiles.add(post.drink.id, { score: post.score ?? DEFAULT_SCORE, note: null });
      this.notice.set($localize`:@@post.addedToCard:${post.drink.name}:drink: è nella tua scheda.`);
    });
  }

  private async load(postId: string): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.post.set(await this.api.post(postId));
      await this.fetchComments(1);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  private async fetchComments(page: number): Promise<void> {
    const result = await this.api.comments(this.postId(), page);
    this.comments.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
    this.total.set(result.total);
    this.page.set(page);
  }

  private async run(call: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await call();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
