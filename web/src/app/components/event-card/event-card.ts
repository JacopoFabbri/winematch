import { Component, computed, inject, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiCard, UiChip, UiCover, UiImageTile } from '@jacopofabbri/ui-kit';
import { WineEvent } from '../../core/api/events.models';
import { ANSWER_LABELS, eventWhen } from '../../core/i18n/event-labels';
import { LanguageService } from '../../core/i18n/languages';

/** An event: first photo, title, when and where, organizer, answers. Composition of library components. */
@Component({
  selector: 'app-event-card',
  imports: [RouterLink, UiCard, UiChip, UiCover, UiImageTile],
  templateUrl: './event-card.html',
  styleUrl: './event-card.scss',
})
export class EventCard {
  private readonly locale = inject(LanguageService).current;

  readonly event = input.required<WineEvent>();
  /** In a list the card links to the event; on the event page it does not. */
  readonly linked = input(true);

  protected readonly photo = computed(() => this.event().photos[0] ?? null);
  protected readonly when = computed(() => eventWhen(this.event().startsAt, this.event().endsAt, this.locale));
  protected readonly where = computed(() => {
    const e = this.event();
    return [e.place?.name, e.city.name].filter(Boolean).join(', ');
  });
  protected readonly organizer = computed(() => this.event().organizer.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`);
  protected readonly photoAlt = computed(() => $localize`:@@event.photoAlt:Foto dell'evento ${this.event().title}:title:`);
  protected readonly answer = computed(() => {
    const answer = this.event().viewerAnswer;
    return answer ? ANSWER_LABELS[answer] : null;
  });
  protected readonly going = computed(() => $localize`:@@event.goingCount:${this.event().counts.going}:count: partecipano`);
}
