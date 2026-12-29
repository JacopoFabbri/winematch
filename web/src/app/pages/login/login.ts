import { Component, computed, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessage } from '../../core/errors/error-messages';

@Component({
  selector: 'app-login',
  imports: [UiPage, UiPageHeader, UiCard, UiAlert, UiButton],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly query = toSignal(inject(ActivatedRoute).queryParamMap);

  /** Set by the gateway when the login fails or cannot start (`?error=LOGIN_FAILED`, `LOGIN_UNAVAILABLE`, `RATE_LIMITED`). */
  protected readonly error = computed(() => {
    const code = this.query()?.get('error');
    return code ? errorMessage(code) : null;
  });

  private readonly returnUrl = computed(() => this.query()?.get('returnUrl') ?? '/');

  protected login(): void {
    this.auth.login(this.returnUrl());
  }

  protected register(): void {
    this.auth.register(this.returnUrl());
  }
}
