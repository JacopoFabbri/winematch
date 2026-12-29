import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, model, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiButton, UiDialog, UiField, UiInput } from '@jacopofabbri/ui-kit';
import { AccountApi } from '../../core/api/account.api';
import { errorMessageOf } from '../../core/errors/error-messages';

/**
 * Deletes the account and everything in it. The user types a confirmation word, because nothing can be recovered;
 * afterwards the session is gone and the browser goes to the login page.
 */
@Component({
  selector: 'app-delete-account-dialog',
  imports: [FormsModule, UiDialog, UiButton, UiField, UiInput, UiAlert],
  templateUrl: './delete-account-dialog.html',
  styleUrl: '../entry-editor-dialog/entry-editor-dialog.scss',
})
export class DeleteAccountDialog {
  private readonly account = inject(AccountApi);
  private readonly document = inject(DOCUMENT);

  readonly open = model(false);

  protected readonly confirmWord = $localize`:@@deleteAccount.word:ELIMINA`;
  protected readonly typed = signal('');
  protected readonly deleting = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly confirmed = computed(() => this.typed().trim().toUpperCase() === this.confirmWord.toUpperCase());
  protected readonly confirmLabel = $localize`:@@deleteAccount.typeLabel:Scrivi ${this.confirmWord}:word: per confermare`;

  protected async delete(): Promise<void> {
    if (!this.confirmed()) {
      return;
    }

    this.deleting.set(true);
    this.error.set(null);
    try {
      await this.account.delete();
      this.document.location.href = this.document.baseURI + 'login';
    } catch (error) {
      this.error.set(errorMessageOf(error));
      this.deleting.set(false);
    }
  }
}
