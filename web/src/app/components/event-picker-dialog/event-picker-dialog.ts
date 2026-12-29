import { Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiDialog, UiEmptyState, UiSkeleton } from '@jacopofabbri/ui-kit';
import { WineEvent } from '../../core/api/events.models';
import { EventsApi } from '../../core/api/events.api';
import { errorMessageOf } from '../../core/errors/error-messages';
import { eventWhen } from '../../core/i18n/event-labels';
import { LanguageService } from '../../core/i18n/languages';

/**
 * "Invita a un evento" from the pool: the user picks one of the events they may invite to; the event goes to the
 * other person in a chat (a temporary one if there is none), like a first message.
 */
@Component({
  selector: 'app-event-picker-dialog',
  imports: [RouterLink, UiDialog, UiButton, UiAlert, UiEmptyState, UiSkeleton],
  templateUrl: './event-picker-dialog.html',
  styleUrl: './event-picker-dialog.scss',
})
export class EventPickerDialog {
  private readonly api = inject(EventsApi);
  private readonly locale = inject(LanguageService).current;

  readonly open = model(false);
  readonly userId = input.required<string>();
  /** The chat the event was sent in. */
  readonly sent = output<string>();

  protected readonly label = $localize`:@@eventPicker.title:Invita a un evento`;
  protected readonly events = signal<readonly WineEvent[] | null>(null);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  constructor() {
    // Read again at every opening: the list may have changed since the last time.
    effect(() => {
      if (this.open()) {
        untracked(() => void this.load());
      }
    });
  }

  private async load(): Promise<void> {
    this.events.set(null);
    this.error.set(null);
    try {
      this.events.set(await this.api.invitable());
    } catch (error) {
      this.error.set(errorMessageOf(error));
      this.events.set([]);
    }
  }

  protected whenOf(event: WineEvent): string {
    return eventWhen(event.startsAt, event.endsAt, this.locale);
  }

  protected async choose(event: WineEvent): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const result = await this.api.invite(event.id, this.userId(), 'Pool');
      this.open.set(false);
      if (result.chatId) {
        this.sent.emit(result.chatId);
      }
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
