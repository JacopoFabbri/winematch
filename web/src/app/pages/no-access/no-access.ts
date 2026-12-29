import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiField, UiInput, UiPage, UiPageHeader, UiSwitch } from '@jacopofabbri/ui-kit';
import { DeleteAccountDialog } from '../../components/delete-account-dialog/delete-account-dialog';
import { adultLimit } from '../../core/adult-limit';
import { AccountApi } from '../../core/api/account.api';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessage, errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';

/**
 * Shown to an account that cannot use WineMatch. Suspended by an admin: it says so. Without the WineMatch role: the 18+ self-declaration (birth date and ticked box, decided with
 * the product owner) opens the application. The account can also be deleted from here (the right to erasure does not
 * wait for the declaration).
 */
@Component({
  selector: 'app-no-access',
  imports: [FormsModule, RouterLink, UiPage, UiPageHeader, UiCard, UiAlert, UiButton, UiField, UiInput, UiSwitch, DeleteAccountDialog],
  templateUrl: './no-access.html',
  styleUrl: '../login/login.scss',
})
export class NoAccess {
  protected readonly auth = inject(AuthService);
  private readonly account = inject(AccountApi);
  private readonly document = inject(DOCUMENT);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);

  protected readonly maxBirthDate = adultLimit();
  protected readonly birthDate = signal('');
  protected readonly adult = signal(false);
  protected readonly fieldErrors = signal<Readonly<Record<string, string>>>({});
  protected readonly busy = signal(false);
  protected readonly deleting = signal(false);
  private readonly failure = signal<string | null>(null);

  protected readonly error = computed(() => {
    const code = this.query()?.get('error');
    return this.failure() ?? (code ? errorMessage(code) : null);
  });

  protected login(): void {
    this.auth.login('/');
  }

  protected logout(): Promise<void> {
    return this.auth.logout();
  }

  protected async declare(): Promise<void> {
    this.busy.set(true);
    this.failure.set(null);
    this.fieldErrors.set({});
    try {
      const result = await this.account.declareAge(this.birthDate() || null, this.adult());
      this.document.location.href = result.redirectUrl;
    } catch (error) {
      const fields = fieldErrorsOf(error);
      this.fieldErrors.set(fields);
      this.failure.set(Object.keys(fields).length ? null : errorMessageOf(error));
      this.busy.set(false);
    }
  }
}
