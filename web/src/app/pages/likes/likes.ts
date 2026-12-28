import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { ProfileCard } from '../../components/profile-card/profile-card';
import { ReceivedLike } from '../../core/api/api.models';
import { PoolApi } from '../../core/api/pool.api';
import { ChatStarter } from '../../core/chat/chat-starter';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';

/** Who liked the user's taste card, newest first. A like is not a match: a chat starts only with a message. */
@Component({
  selector: 'app-likes',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiSkeleton, ProfileCard],
  templateUrl: './likes.html',
  styleUrl: './likes.scss',
})
export class Likes implements OnInit {
  private readonly pool = inject(PoolApi);
  private readonly chats = inject(ChatStarter);
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium' });

  protected readonly items = signal<readonly ReceivedLike[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => this.items().length < this.total());

  async ngOnInit(): Promise<void> {
    await this.fetch(1);
    this.loading.set(false);
  }

  protected likedOn(like: ReceivedLike): string {
    return $localize`:@@likes.on:Il ${this.dates.format(new Date(like.likedAt))}:date:`;
  }

  protected async loadMore(): Promise<void> {
    await this.fetch(this.page() + 1);
  }

  private async fetch(page: number): Promise<void> {
    this.error.set(null);
    try {
      const result = await this.pool.received(page);
      this.items.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  /** Opens the chat with this person (a new temporary one if there is none). */
  protected async write(userId: string): Promise<void> {
    this.error.set(null);
    try {
      await this.chats.open(userId);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
