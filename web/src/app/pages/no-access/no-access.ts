import { DOCUMENT } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { DeleteAccountDialog } from '../../components/delete-account-dialog/delete-account-dialog';
import { AccountApi } from '../../core/api/account.api';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessage, errorMessageOf } from '../../core/errors/error-messages';

/**
 * Shown to an account without the WineMatch role: the age check (18+) opens the application. The gateway comes back
 * here with `?error=CODE` when the check fails; the account can also be deleted from here (the right to erasure does
 * not wait for the check).
 */
@Component({
  selector: 'app-no-access',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiAlert, UiButton, DeleteAccountDialog],
  templateUrl: './no-access.html',
  styleUrl: '../login/login.scss',
})
export class NoAccess {
  protected readonly auth = inject(AuthService);
  private readonly account = inject(AccountApi);
  private readonly document = inject(DOCUMENT);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);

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

  protected async verify(): Promise<void> {
    this.busy.set(true);
    this.failure.set(null);
    try {
      const start = await this.account.startAgeVerification();
      this.document.location.href = start.redirectUrl;
    } catch (error) {
      this.failure.set(errorMessageOf(error));
      this.busy.set(false);
    }
  }
}
