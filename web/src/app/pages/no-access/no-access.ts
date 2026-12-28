import { Component, inject } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { AuthService } from '../../core/auth/auth.service';

/**
 * Shown to an account without the WineMatch role: the age check (18+) opens the application. Until the check exists
 * (plan, phase 8) the page only explains it.
 */
@Component({
  selector: 'app-no-access',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiAlert, UiButton],
  templateUrl: './no-access.html',
  styleUrl: '../login/login.scss',
})
export class NoAccess {
  protected readonly auth = inject(AuthService);

  protected login(): void {
    this.auth.login('/');
  }

  protected logout(): Promise<void> {
    return this.auth.logout();
  }
}
