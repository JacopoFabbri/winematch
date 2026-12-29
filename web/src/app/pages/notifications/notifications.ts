import { Component, DestroyRef, OnInit, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiChip, UiEmptyState, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { filter } from 'rxjs';
import { NotificationsApi } from '../../core/api/notifications.api';
import { ReportTarget } from '../../core/api/moderation.models';
import { AppNotification } from '../../core/api/notifications.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { LiveEvent, LiveEvents } from '../../core/live/live-events';
import { UnreadCounts } from '../../core/live/unread-counts';

/** The bell: who wrote, who replied, who liked the taste card. Opening the page marks everything as read. */
@Component({
  selector: 'app-notifications',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiChip, UiAlert, UiEmptyState, UiSkeleton],
  templateUrl: './notifications.html',
  styleUrl: './notifications.scss',
})
export class Notifications implements OnInit {
  private readonly api = inject(NotificationsApi);
  private readonly counts = inject(UnreadCounts);
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium', timeStyle: 'short' });

  protected readonly items = signal<readonly AppNotification[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => this.items().length < this.total());

  constructor() {
    inject(LiveEvents)
      .events.pipe(filter(isNotification), takeUntilDestroyed(inject(DestroyRef)))
      .subscribe(() => void this.refresh());
  }

  async ngOnInit(): Promise<void> {
    await this.refresh();
    this.loading.set(false);
  }

  protected textOf(item: AppNotification): string {
    const name = item.actorName ?? $localize`:@@notifications.someone:Qualcuno`;
    switch (item.type) {
      case 'ChatStarted':
        return $localize`:@@notifications.chatStarted:${name}:name: ti ha scritto.`;
      case 'ChatBecamePermanent':
        return $localize`:@@notifications.chatPermanent:${name}:name: ha risposto: la chat ora è definitiva.`;
      case 'LikeReceived':
        return $localize`:@@notifications.like:A ${name}:name: piace la tua scheda gusti.`;
      case 'FollowRequested':
        return $localize`:@@notifications.followRequested:${name}:name: vuole seguirti.`;
      case 'PostTagged':
        return $localize`:@@notifications.postTagged:${name}:name: ti ha taggato in un post.`;
      case 'PostCommented':
        return $localize`:@@notifications.postCommented:${name}:name: ha commentato il tuo post.`;
      case 'PostLiked':
        return $localize`:@@notifications.postLiked:A ${name}:name: piace il tuo post.`;
      case 'EventInvited':
        return $localize`:@@notifications.eventInvited:${name}:name: ti ha invitato a un evento.`;
      case 'EventAnswered':
        return $localize`:@@notifications.eventAnswered:${name}:name: ha risposto al tuo evento.`;
      case 'EventCommented':
        return $localize`:@@notifications.eventCommented:${name}:name: ha commentato il tuo evento.`;
      case 'ContentRemoved':
        return this.removedText(item.contentType);
    }
  }

  private removedText(contentType: ReportTarget | null | undefined): string {
    switch (contentType) {
      case 'Post':
        return $localize`:@@notifications.removedPost:I moderatori hanno rimosso un tuo post.`;
      case 'PostComment':
      case 'EventComment':
        return $localize`:@@notifications.removedComment:I moderatori hanno rimosso un tuo commento.`;
      case 'Event':
        return $localize`:@@notifications.removedEvent:I moderatori hanno rimosso un tuo evento.`;
      case 'ProfilePhoto':
        return $localize`:@@notifications.removedPhoto:I moderatori hanno rimosso una foto del tuo profilo.`;
      default:
        return $localize`:@@notifications.removed:I moderatori hanno rimosso un tuo contenuto.`;
    }
  }

  /** Null: there is nothing left to open. */
  protected linkOf(item: AppNotification): readonly string[] | null {
    if (item.type === 'ContentRemoved') {
      return null;
    }
    if (item.chatId) {
      return ['/chats', item.chatId];
    }
    if (item.postId) {
      return ['/posts', item.postId];
    }
    if (item.eventId) {
      return ['/events', item.eventId];
    }
    return item.type === 'FollowRequested' ? ['/follows', 'requests'] : ['/likes'];
  }

  protected dateOf(item: AppNotification): string {
    return this.dates.format(new Date(item.createdAt));
  }

  protected async loadMore(): Promise<void> {
    await this.fetch(this.page() + 1);
  }

  private async refresh(): Promise<void> {
    await this.fetch(1);
    if (this.items().some(isUnread)) {
      await this.api.markRead().catch(() => undefined);
      void this.counts.refresh();
    }
  }

  private async fetch(page: number): Promise<void> {
    this.error.set(null);
    try {
      const result = await this.api.list(page);
      this.items.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}

function isNotification(event: LiveEvent): boolean {
  return event.type === 'notification';
}

function isUnread(item: AppNotification): boolean {
  return item.readAt === null;
}
