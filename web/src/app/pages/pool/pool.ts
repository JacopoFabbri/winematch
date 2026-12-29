import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal, viewChild } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader, UiSkeleton, UiSwipeDeck, UiSwipeDirection, UiSwipeStamp } from '@jacopofabbri/ui-kit';
import { EventCard } from '../../components/event-card/event-card';
import { EventPickerDialog } from '../../components/event-picker-dialog/event-picker-dialog';
import { PoolFiltersDialog } from '../../components/pool-filters-dialog/pool-filters-dialog';
import { ProfileCard } from '../../components/profile-card/profile-card';
import { MIN_DRINKS_TO_APPEAR, PoolCard, PoolSettings } from '../../core/api/api.models';
import { PoolApi } from '../../core/api/pool.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { ChatStarter } from '../../core/chat/chat-starter';
import { errorMessageOf } from '../../core/errors/error-messages';
import { countryName } from '../../core/i18n/countries';
import { GENDER_LABELS } from '../../core/i18n/drink-labels';
import { LanguageService } from '../../core/i18n/languages';

/** Cards asked per call; the next call starts when fewer than REFILL_AT are left. */
const PAGE_SIZE = 10;
const REFILL_AT = 3;

const LIKE: UiSwipeDirection = 'right';
const NEXT: UiSwipeDirection = 'left';

/**
 * The pool: one card at a time, mixed similar and different tastes. Right (or "Mi piace") likes the taste card,
 * left (or "Avanti") goes on; either way the card never comes back. About one card in ten is an event near the user:
 * either direction goes on, "Apri" opens it. "Invita a un evento" sends one of the user's events in a chat.
 */
@Component({
  selector: 'app-pool',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiSkeleton, UiSwipeDeck, ProfileCard, EventCard, PoolFiltersDialog, EventPickerDialog],
  templateUrl: './pool.html',
  styleUrl: './pool.scss',
})
export class Pool implements OnInit {
  private readonly pool = inject(PoolApi);
  private readonly chats = inject(ChatStarter);
  private readonly profiles = inject(ProfilesApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);
  private readonly deck = viewChild(UiSwipeDeck);

  protected readonly directions: readonly UiSwipeDirection[] = [NEXT, LIKE];
  protected readonly stamps: Partial<Record<UiSwipeDirection, UiSwipeStamp>> = {
    [LIKE]: { label: $localize`:@@pool.stampLike:Mi piace`, tone: 'success' },
    [NEXT]: { label: $localize`:@@pool.stampNext:Avanti`, tone: 'neutral' },
  };

  protected readonly queue = signal<readonly PoolCard[]>([]);
  protected readonly settings = signal<PoolSettings | null>(null);
  protected readonly myDrinks = signal<number | null>(null);
  protected readonly loading = signal(true);
  protected readonly fetching = signal(false);
  protected readonly exhausted = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly filtersOpen = signal(false);
  /** The person of the card being invited to an event. */
  protected readonly inviting = signal<string | null>(null);

  protected readonly current = computed(() => this.queue()[0] ?? null);
  protected readonly next = computed(() => this.queue()[1] ?? null);
  protected readonly nextEvent = computed(() => this.next()?.event ?? null);
  protected readonly nextProfile = computed(() => (this.next()?.profile ? this.next() : null));
  protected readonly hidden = computed(() => {
    const drinks = this.myDrinks();
    return drinks !== null && drinks < MIN_DRINKS_TO_APPEAR;
  });
  protected readonly hiddenMessage = $localize`:@@pool.hidden:Con meno di ${MIN_DRINKS_TO_APPEAR}:min: bevande nella scheda gli altri non ti vedono nella pool: completala dal tuo profilo.`;
  protected readonly filtersSummary = computed(() => {
    const s = this.settings();
    if (!s) {
      return '';
    }
    const place = s.cityName ?? (s.countryCode ? countryName(s.countryCode, this.language.current) : $localize`:@@pool.everywhere:Tutto il mondo`);
    const genders = s.genders.length ? s.genders.map((g) => GENDER_LABELS[g]).join(', ') : $localize`:@@pool.allGenders:Tutti i generi`;
    const ages = $localize`:@@pool.ages:${s.minAge}:min:-${s.maxAge}:max: anni`;
    return [place, ages, genders].join(' · ');
  });

  async ngOnInit(): Promise<void> {
    try {
      const [me, settings] = await Promise.all([this.profiles.get('me'), this.pool.settings()]);
      this.myDrinks.set(me.card.wine + me.card.beer + me.card.amaro);
      this.settings.set(settings);
      await this.refill();
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.error?.code === 'PROFILE_NOT_FOUND') {
        await this.router.navigateByUrl('/profile/edit');
        return;
      }
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  protected kindLabel(card: PoolCard): string {
    switch (card.kind) {
      case 'Similar':
        return $localize`:@@pool.similar:Simile a te`;
      case 'Different':
        return $localize`:@@pool.different:Qualcosa di diverso`;
      case 'Event':
        return $localize`:@@pool.event:Un evento vicino a te`;
    }
  }

  protected async onInviteSent(chatId: string): Promise<void> {
    await this.router.navigate(['/chats', chatId]);
  }

  protected fling(direction: UiSwipeDirection): void {
    this.deck()?.fling(direction);
  }

  /** The card has flown off: record the choice, show the next one, ask for more when few are left. */
  protected async onSwiped(direction: UiSwipeDirection): Promise<void> {
    const card = this.current();
    if (!card) {
      return;
    }
    this.queue.update((list) => list.slice(1));
    this.error.set(null);
    try {
      if (card.event) {
        await this.pool.markSeen([], [card.event.id]);
      } else if (card.profile && direction === LIKE) {
        await this.pool.like(card.profile.userId);
      } else if (card.profile) {
        await this.pool.markSeen([card.profile.userId]);
      }
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
    if (this.queue().length < REFILL_AT && !this.exhausted()) {
      await this.refill();
    }
  }

  protected async onFiltersSaved(settings: PoolSettings): Promise<void> {
    this.settings.set(settings);
    this.queue.set([]);
    this.exhausted.set(false);
    await this.refill();
  }

  /** The server returns the unseen cards again until they are marked: the ones already queued are skipped. */
  private async refill(): Promise<void> {
    if (this.fetching()) {
      return;
    }
    this.fetching.set(true);
    try {
      const page = await this.pool.next(PAGE_SIZE);
      const queued = new Set(this.queue().map(keyOf));
      const fresh = page.items.filter((c) => !queued.has(keyOf(c)));
      this.queue.update((list) => [...list, ...fresh]);
      this.exhausted.set(page.items.length < PAGE_SIZE);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.fetching.set(false);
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

/** The same profile or event is queued once. */
function keyOf(card: PoolCard): string {
  return card.event ? `event:${card.event.id}` : `user:${card.profile?.userId}`;
}
