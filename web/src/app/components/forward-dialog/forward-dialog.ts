import { Component, effect, inject, input, model, output, signal, untracked } from '@angular/core';
import { UiAlert, UiButton, UiDialog, UiEmptyState, UiSkeleton } from '@jacopofabbri/ui-kit';
import { EventsApi } from '../../core/api/events.api';
import { SocialApi } from '../../core/api/social.api';
import { FollowUser } from '../../core/api/social.models';
import { errorMessageOf } from '../../core/errors/error-messages';

/** Forwards an event to someone the user follows: it goes to their "Inviti ricevuti", not to a chat. */
@Component({
  selector: 'app-forward-dialog',
  imports: [UiDialog, UiButton, UiAlert, UiEmptyState, UiSkeleton],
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
    this.error.set(null);
    try {
      this.people.set((await this.social.list('following')).items);
    } catch (error) {
      this.error.set(errorMessageOf(error));
      this.people.set([]);
    }
  }

  protected isInvited(user: FollowUser): boolean {
    return this.invited().has(user.userId);
  }

  protected async invite(user: FollowUser): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.events.invite(this.eventId(), user.userId, 'Forward');
      this.invited.update((set) => new Set([...set, user.userId]));
      this.forwarded.emit();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
