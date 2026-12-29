import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { ModerationApi } from '../../core/api/moderation.api';
import { FollowUser } from '../../core/api/social.models';
import { errorMessageOf } from '../../core/errors/error-messages';

/** The people the user blocked: unblocking does not bring back the follows removed by the block. */
@Component({
  selector: 'app-blocked',
  imports: [UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState],
  templateUrl: './blocked.html',
  styleUrl: '../admin-drinks/admin-drinks.scss',
})
export class Blocked implements OnInit {
  private readonly moderation = inject(ModerationApi);

  protected readonly users = signal<readonly FollowUser[] | null>(null);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => (this.users()?.length ?? 0) < this.total());

  async ngOnInit(): Promise<void> {
    await this.load(1);
  }

  protected async loadMore(): Promise<void> {
    await this.load(this.page() + 1);
  }

  protected async unblock(user: FollowUser): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.moderation.unblock(user.userId);
      this.users.update((list) => (list ?? []).filter((u) => u.userId !== user.userId));
      this.total.update((n) => n - 1);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  private async load(page: number): Promise<void> {
    try {
      const result = await this.moderation.blocked(page);
      this.users.update((list) => (page === 1 ? result.items : [...(list ?? []), ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
