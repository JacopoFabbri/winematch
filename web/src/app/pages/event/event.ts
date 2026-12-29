import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiChip, UiField, UiImageTile, UiInput, UiPage, UiSkeleton } from '@jacopofabbri/ui-kit';
import { ReportDialog } from '../../components/report-dialog/report-dialog';
import { ReportSubject } from '../../core/api/moderation.models';
import { EventCard } from '../../components/event-card/event-card';
import { ForwardDialog } from '../../components/forward-dialog/forward-dialog';
import { EventsApi } from '../../core/api/events.api';
import { EventAnswer, Guest, WineEvent } from '../../core/api/events.models';
import { COMMENT_TEXT_MAX, PostComment } from '../../core/api/social.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { ANSWER_LABELS, EVENT_ANSWERS } from '../../core/i18n/event-labels';
import { LanguageService } from '../../core/i18n/languages';

/**
 * One event: photos, details, the answer buttons (when the organizer turned them on), the guests (for whom may see
 * them), forwarding, comments; the organizer edits or deletes it.
 */
@Component({
  selector: 'app-event',
  imports: [FormsModule, RouterLink, UiPage, UiCard, UiButton, UiAlert, UiChip, UiField, UiInput, UiImageTile, UiSkeleton, EventCard, ForwardDialog, ReportDialog],
  templateUrl: './event.html',
  styleUrl: './event.scss',
})
export class EventDetail {
  private readonly api = inject(EventsApi);
  private readonly router = inject(Router);
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium', timeStyle: 'short' });

  readonly eventId = input.required<string>();

  protected readonly answers = EVENT_ANSWERS;
  protected readonly maxComment = COMMENT_TEXT_MAX;
  protected readonly event = signal<WineEvent | null>(null);
  protected readonly guests = signal<readonly Guest[] | null>(null);
  protected readonly comments = signal<readonly PostComment[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly text = signal('');
  protected readonly forwarding = signal(false);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly reportOpen = signal(false);
  protected readonly reportSubject = signal<ReportSubject | null>(null);
  protected readonly hasMore = computed(() => this.comments().length < this.total());
  protected readonly otherPhotos = computed(() => this.event()?.photos.slice(1) ?? []);

  constructor() {
    effect(() => {
      void this.load(this.eventId());
    });
  }

  protected answerLabel(answer: EventAnswer): string {
    return ANSWER_LABELS[answer];
  }

  protected countOf(event: WineEvent, answer: EventAnswer): number {
    return answer === 'Going' ? event.counts.going : answer === 'Maybe' ? event.counts.maybe : event.counts.notGoing;
  }

  protected guestName(guest: Guest): string {
    return guest.user.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`;
  }

  protected reportEvent(event: WineEvent): void {
    const excerpt = [event.title, event.description].filter(Boolean).join('\n');
    this.reportSubject.set({ targetType: 'Event', targetId: event.id, ownerId: event.organizer.userId, excerpt });
    this.reportOpen.set(true);
  }

  protected reportComment(comment: PostComment): void {
    this.reportSubject.set({
      targetType: 'EventComment',
      targetId: comment.id,
      parentId: this.eventId(),
      ownerId: comment.author.userId,
      excerpt: comment.text,
    });
    this.reportOpen.set(true);
  }

  protected onReported(): void {
    this.notice.set($localize`:@@report.sent:Segnalazione inviata: la vedranno i moderatori.`);
  }

  protected nameOf(comment: PostComment): string {
    return comment.author.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`;
  }

  protected dateOf(comment: PostComment): string {
    return this.dates.format(new Date(comment.createdAt));
  }

  protected inviterLabel(event: WineEvent): string | null {
    const by = event.invitedBy;
    return by ? $localize`:@@event.invitedBy:Ti ha invitato ${by.displayName ?? '—'}:name:` : null;
  }

  /** The same answer again takes it back. */
  protected async answer(answer: EventAnswer): Promise<void> {
    const event = this.event();
    if (!event) {
      return;
    }
    await this.run(async () => {
      const updated = event.viewerAnswer === answer ? await this.api.clearAnswer(event.id) : await this.api.answer(event.id, answer);
      this.event.set(updated);
      await this.loadGuests(updated);
    });
  }

  protected async deleteEvent(): Promise<void> {
    const event = this.event();
    if (!event) {
      return;
    }
    await this.run(async () => {
      await this.api.delete(event.id);
      await this.router.navigateByUrl('/events');
    });
  }

  protected async comment(): Promise<void> {
    const event = this.event();
    const text = this.text().trim();
    if (!event || !text) {
      return;
    }
    await this.run(async () => {
      const added = await this.api.addComment(event.id, text);
      this.text.set('');
      this.comments.update((list) => [...list, added]);
      this.total.update((n) => n + 1);
    });
  }

  protected async deleteComment(comment: PostComment): Promise<void> {
    const event = this.event();
    if (!event) {
      return;
    }
    await this.run(async () => {
      await this.api.deleteComment(event.id, comment.id);
      this.comments.update((list) => list.filter((c) => c.id !== comment.id));
      this.total.update((n) => n - 1);
    });
  }

  protected async loadMore(): Promise<void> {
    await this.run(() => this.fetchComments(this.page() + 1));
  }

  protected async onForwarded(): Promise<void> {
    const event = this.event();
    if (event) {
      await this.loadGuests(event);
    }
  }

  private async load(eventId: string): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      const event = await this.api.get(eventId);
      this.event.set(event);
      await Promise.all([this.loadGuests(event), this.fetchComments(1)]);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  private async loadGuests(event: WineEvent): Promise<void> {
    this.guests.set(event.canSeeGuests ? (await this.api.guests(event.id)).items : null);
  }

  private async fetchComments(page: number): Promise<void> {
    const result = await this.api.comments(this.eventId(), page);
    this.comments.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
    this.total.set(result.total);
    this.page.set(page);
  }

  private async run(call: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await call();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
