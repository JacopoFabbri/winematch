import { NgTemplateOutlet } from '@angular/common';
import { Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { UiAlert, UiButton, UiDialog, UiEmptyState, UiSearchField, UiSkeleton } from '@jacopofabbri/ui-kit';
import { EventsApi } from '../../core/api/events.api';
import { SocialApi } from '../../core/api/social.api';
import { FollowUser, MIN_NAME_SEARCH, ProfileMatch } from '../../core/api/social.models';
import { errorMessageOf } from '../../core/errors/error-messages';

/** Forwards an event to someone the user follows or finds by name: it goes to their "Inviti ricevuti", not to a chat. */
@Component({
  selector: 'app-forward-dialog',
  imports: [NgTemplateOutlet, UiDialog, UiButton, UiAlert, UiEmptyState, UiSearchField, UiSkeleton],
  templateUrl: './forward-dialog.html',
  styleUrl: './forward-dialog.scss',
})
export class ForwardDialog {
  private readonly events = inject(EventsApi);
  private readonly social = inject(SocialApi);

  readonly open = model(false);
  readonly eventId = input.required<string>();
  readonly forwarded = output<void>();

  protected readonly label = $localize`:@@forward.title:Invita qualcuno`;
  protected readonly people = signal<readonly FollowUser[] | null>(null);
  /** The people found by name; null shows the followed ones. */
  protected readonly found = signal<readonly ProfileMatch[] | null>(null);
  protected readonly query = signal('');
  protected readonly searching = signal(false);
  protected readonly invited = signal<ReadonlySet<string>>(new Set());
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
    this.people.set(null);
    this.found.set(null);
    this.query.set('');
    this.error.set(null);
    try {
      this.people.set((await this.social.list('following')).items);
    } catch (error) {
      this.error.set(errorMessageOf(error));
      this.people.set([]);
    }
  }

  /** An empty search goes back to the followed people. */
  protected async search(text: string): Promise<void> {
    const name = text.trim();
    this.error.set(null);
    if (!name) {
      this.found.set(null);
      return;
    }
    if (name.length < MIN_NAME_SEARCH) {
      this.error.set($localize`:@@forward.tooShort:Scrivi almeno due lettere del nome.`);
      return;
    }
    this.searching.set(true);
    try {
      this.found.set(await this.social.search(name));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.searching.set(false);
    }
  }

  protected isInvited(userId: string): boolean {
    return this.invited().has(userId);
  }

  protected async invite(userId: string): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.events.invite(this.eventId(), userId, 'Forward');
      this.invited.update((set) => new Set([...set, userId]));
      this.forwarded.emit();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
