import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { EventCard } from '../../components/event-card/event-card';
import { EventsApi } from '../../core/api/events.api';
import { Invitation } from '../../core/api/events.models';
import { errorMessageOf } from '../../core/errors/error-messages';

/** "Inviti ricevuti": the events someone forwarded to the user, newest first. */
@Component({
  selector: 'app-event-invitations',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiSkeleton, EventCard],
  templateUrl: './event-invitations.html',
  styleUrl: './event-invitations.scss',
})
export class EventInvitations implements OnInit {
  private readonly api = inject(EventsApi);

  protected readonly items = signal<readonly Invitation[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => this.items().length < this.total());

  async ngOnInit(): Promise<void> {
    await this.fetch(1);
    this.loading.set(false);
  }

  protected inviter(item: Invitation): string {
    const name = item.invitedBy.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`;
    return $localize`:@@invitations.from:Invito di ${name}:name:`;
  }

  protected async loadMore(): Promise<void> {
    await this.fetch(this.page() + 1);
  }

  private async fetch(page: number): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const result = await this.api.invitations(page);
      this.items.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
