import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiPage, UiPageHeader, UiSkeleton, UiSwitch } from '@jacopofabbri/ui-kit';
import { NotificationsApi } from '../../core/api/notifications.api';
import { NotificationChannels, NotificationPreferences, NotificationType } from '../../core/api/notifications.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { PushService } from '../../core/notifications/push.service';

type Channel = 'inApp' | 'push' | 'email';

/** Which notification arrives where: in the app, as a browser push, by email. Push needs this browser's permission. */
@Component({
  selector: 'app-notification-settings',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiSwitch, UiAlert, UiSkeleton],
  templateUrl: './notification-settings.html',
  styleUrl: './notification-settings.scss',
})
export class NotificationSettings implements OnInit {
  private readonly api = inject(NotificationsApi);
  private readonly language = inject(LanguageService);
  protected readonly push = inject(PushService);

  protected readonly preferences = signal<NotificationPreferences | null>(null);
  protected readonly items = signal<readonly NotificationChannels[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly saved = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly pushHere = signal(false);
  protected readonly pushDenied = signal(false);

  async ngOnInit(): Promise<void> {
    try {
      this.apply(await this.api.preferences());
      this.pushHere.set(await this.push.subscribed());
      this.pushDenied.set(this.push.permission() === 'denied');
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  protected typeLabel(type: NotificationType): string {
    switch (type) {
      case 'ChatStarted':
        return $localize`:@@settings.chatStarted:Qualcuno ti scrive per la prima volta`;
      case 'ChatBecamePermanent':
        return $localize`:@@settings.chatPermanent:Una chat diventa definitiva`;
      case 'LikeReceived':
        return $localize`:@@settings.like:Un like alla tua scheda gusti`;
      case 'FollowRequested':
        return $localize`:@@settings.followRequested:Qualcuno chiede di seguirti`;
      case 'PostTagged':
        return $localize`:@@settings.postTagged:Qualcuno ti tagga in un post`;
      case 'PostCommented':
        return $localize`:@@settings.postCommented:Un commento a un tuo post`;
      case 'PostLiked':
        return $localize`:@@settings.postLiked:Un like a un tuo post`;
      case 'EventInvited':
        return $localize`:@@settings.eventInvited:Qualcuno ti invita a un evento`;
      case 'EventAnswered':
        return $localize`:@@settings.eventAnswered:Qualcuno partecipa a un tuo evento`;
      case 'EventCommented':
        return $localize`:@@settings.eventCommented:Un commento a un tuo evento`;
      case 'ContentRemoved':
        return $localize`:@@settings.contentRemoved:I moderatori rimuovono un tuo contenuto`;
    }
  }

  protected set(type: NotificationType, channel: Channel, value: boolean): void {
    this.saved.set(false);
    this.items.update((items) => items.map((item) => (item.type === type ? { ...item, [channel]: value } : item)));
  }

  protected async save(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    try {
      // The language of the emails and pushes is the one of the site the user is reading now.
      this.apply(await this.api.savePreferences({ language: this.language.current, items: this.items() }));
      this.saved.set(true);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.saving.set(false);
    }
  }

  protected async enablePush(): Promise<void> {
    this.error.set(null);
    try {
      const result = await this.push.enable();
      this.pushHere.set(result === 'enabled');
      this.pushDenied.set(result === 'denied');
      this.apply(await this.api.preferences());
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  protected async disablePush(): Promise<void> {
    this.error.set(null);
    try {
      await this.push.disable();
      this.pushHere.set(false);
      this.apply(await this.api.preferences());
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  private apply(preferences: NotificationPreferences): void {
    this.preferences.set(preferences);
    this.items.set(preferences.items);
  }
}
