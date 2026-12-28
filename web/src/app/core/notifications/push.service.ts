import { Injectable, inject } from '@angular/core';
import { NotificationsApi } from '../api/notifications.api';
import { LanguageService } from '../i18n/languages';

/** The service worker that shows push notifications; `lang` chooses the language of its texts. */
const WORKER = 'push-sw.js';

export type PushEnableResult = 'enabled' | 'denied' | 'unsupported';

/**
 * Browser push (Web Push with VAPID). The server encrypts the payload for this browser's keys: the push service
 * (Google, Mozilla, Apple) cannot read it.
 */
@Injectable({ providedIn: 'root' })
export class PushService {
  private readonly api = inject(NotificationsApi);
  private readonly language = inject(LanguageService);

  supported(): boolean {
    return typeof navigator !== 'undefined' && 'serviceWorker' in navigator && typeof window !== 'undefined' && 'PushManager' in window && 'Notification' in window;
  }

  permission(): NotificationPermission | null {
    return this.supported() ? Notification.permission : null;
  }

  async subscribed(): Promise<boolean> {
    return (await this.subscription()) !== null;
  }

  async enable(): Promise<PushEnableResult> {
    if (!this.supported()) {
      return 'unsupported';
    }

    if ((await Notification.requestPermission()) !== 'granted') {
      return 'denied';
    }

    await navigator.serviceWorker.register(`${WORKER}?lang=${this.language.current}`);
    const registration = await navigator.serviceWorker.ready;
    const key = await this.api.pushKey();
    const subscription =
      (await registration.pushManager.getSubscription()) ??
      (await registration.pushManager.subscribe({ userVisibleOnly: true, applicationServerKey: base64UrlToBytes(key) as BufferSource }));
    await this.api.subscribe(subscription.endpoint, base64Of(subscription.getKey('p256dh')), base64Of(subscription.getKey('auth')));
    return 'enabled';
  }

  async disable(): Promise<void> {
    const subscription = await this.subscription();
    if (!subscription) {
      return;
    }

    await this.api.unsubscribe(subscription.endpoint);
    await subscription.unsubscribe();
  }

  private async subscription(): Promise<PushSubscription | null> {
    if (!this.supported()) {
      return null;
    }

    const registration = await navigator.serviceWorker.getRegistration();
    return registration ? registration.pushManager.getSubscription() : null;
  }
}

function base64UrlToBytes(value: string): Uint8Array {
  const base64 = value.replace(/-/g, '+').replace(/_/g, '/').padEnd(Math.ceil(value.length / 4) * 4, '=');
  return Uint8Array.from(atob(base64), (c) => c.charCodeAt(0));
}

/** The gateway reads the keys as byte arrays, i.e. standard base64 in JSON. */
function base64Of(buffer: ArrayBuffer | null): string {
  let binary = '';
  for (const byte of new Uint8Array(buffer ?? new ArrayBuffer(0))) {
    binary += String.fromCharCode(byte);
  }

  return btoa(binary);
}
