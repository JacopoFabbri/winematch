import { Component, computed, effect, input, model, output, signal } from '@angular/core';
import { UiAlert, UiButton, UiChip, UiDialog } from '@jacopofabbri/ui-kit';
import { groupsOf } from '../../core/chat/safety-code';
import { readSafetyQr, safetyQrImage } from '../../core/chat/safety-qr';

export type SafetyCheck = 'match' | 'mismatch' | 'unreadable';

/**
 * The safety code of a chat, to compare with the other person: read aloud on a call, or in person with a photo of
 * their QR code. Only a comparison (the user's or the QR's) marks it verified.
 */
@Component({
  selector: 'app-safety-code-dialog',
  imports: [UiDialog, UiButton, UiAlert, UiChip],
  templateUrl: './safety-code-dialog.html',
  styleUrls: ['../entry-editor-dialog/entry-editor-dialog.scss', './safety-code-dialog.scss'],
})
export class SafetyCodeDialog {
  readonly open = model(false);
  readonly code = input.required<string>();
  readonly verified = input(false);
  /** The other person. */
  readonly name = input.required<string>();
  readonly verifiedChange = output<boolean>();

  protected readonly groups = computed(() => groupsOf(this.code()));
  protected readonly image = signal<string | null>(null);
  protected readonly check = signal<SafetyCheck | null>(null);
  protected readonly reading = signal(false);
  protected readonly intro = computed(
    () => $localize`:@@safety.intro:Confronta questo codice con quello che vede ${this.name()}:name:, a voce o di persona. Se è uguale, nessuno si è messo in mezzo alla vostra chat.`,
  );

  constructor() {
    effect(() => {
      const code = this.code();
      this.check.set(null);
      // Without the image the digits are still there.
      safetyQrImage(code)
        .then((image) => this.image.set(code === this.code() ? image : null))
        .catch(() => this.image.set(null));
    });
  }

  protected async onPhoto(event: Event): Promise<void> {
    const picker = event.target as HTMLInputElement;
    const photo = picker.files?.[0];
    picker.value = '';
    if (photo) {
      await this.checkPhoto(photo);
    }
  }

  private async checkPhoto(photo: Blob): Promise<void> {
    this.reading.set(true);
    const read = await readSafetyQr(photo).catch(() => null);
    this.reading.set(false);
    this.compare(read);
  }

  protected compare(read: string | null): void {
    this.check.set(read === null ? 'unreadable' : read === this.code() ? 'match' : 'mismatch');
    if (this.check() === 'match') {
      this.verifiedChange.emit(true);
    } else if (this.check() === 'mismatch') {
      this.verifiedChange.emit(false);
    }
  }
}
