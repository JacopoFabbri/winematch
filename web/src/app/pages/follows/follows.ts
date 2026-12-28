import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { SocialApi } from '../../core/api/social.api';
import { FollowList, FollowUser } from '../../core/api/social.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { UnreadCounts } from '../../core/live/unread-counts';

const LISTS: readonly FollowList[] = ['requests', 'followers', 'following'];

/** The own follow requests (accept or decline), followers (remove) and followed people (stop following). */
@Component({
  selector: 'app-follows',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiSkeleton],
  templateUrl: './follows.html',
  styleUrl: './follows.scss',
})
export class Follows {
  private readonly api = inject(SocialApi);
  private readonly counts = inject(UnreadCounts);
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium' });

  /** Route parameter. */
  readonly list = input<string>('requests');

  protected readonly lists = LISTS;
  protected readonly current = computed<FollowList>(() => (LISTS.includes(this.list() as FollowList) ? (this.list() as FollowList) : 'requests'));
  protected readonly items = signal<readonly FollowUser[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly loading = signal(true);
  protected readonly busy = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => this.items().length < this.total());
  protected readonly emptyMessage = computed(() => {
    switch (this.current()) {
      case 'requests':
        return $localize`:@@follows.emptyRequests:Nessuna richiesta in attesa.`;
      case 'followers':
        return $localize`:@@follows.emptyFollowers:Nessuno ti segue ancora.`;
      case 'following':
        return $localize`:@@follows.emptyFollowing:Non segui ancora nessuno.`;
    }
  });

  constructor() {
    effect(() => {
      void this.reload(this.current());
    });
  }

  protected labelOf(list: FollowList): string {
    switch (list) {
      case 'requests':
        return $localize`:@@follows.requests:Richieste`;
      case 'followers':
        return $localize`:@@follows.followers:Follower`;
      case 'following':
        return $localize`:@@follows.following:Seguiti`;
    }
  }

  protected sinceOf(user: FollowUser): string {
    return $localize`:@@follows.since:Dal ${this.dates.format(new Date(user.since))}:date:`;
  }

  protected async accept(user: FollowUser): Promise<void> {
    await this.act(user, () => this.api.accept(user.userId));
  }

  protected async decline(user: FollowUser): Promise<void> {
    await this.act(user, () => this.api.decline(user.userId));
  }

  protected async removeFollower(user: FollowUser): Promise<void> {
    await this.act(user, () => this.api.removeFollower(user.userId));
  }

  protected async unfollow(user: FollowUser): Promise<void> {
    await this.act(user, () => this.api.unfollow(user.userId));
  }

  protected async loadMore(): Promise<void> {
    await this.fetch(this.page() + 1);
  }

  private async act(user: FollowUser, call: () => Promise<unknown>): Promise<void> {
    this.busy.set(user.userId);
    this.error.set(null);
    try {
      await call();
      this.items.update((list) => list.filter((u) => u.userId !== user.userId));
      this.total.update((n) => n - 1);
      void this.counts.refresh();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(null);
    }
  }

  private async reload(list: FollowList): Promise<void> {
    this.loading.set(true);
    this.items.set([]);
    await this.fetch(1, list);
    this.loading.set(false);
  }

  private async fetch(page: number, list = this.current()): Promise<void> {
    this.error.set(null);
    try {
      const result = await this.api.list(list, page);
      this.items.update((items) => (page === 1 ? result.items : [...items, ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
