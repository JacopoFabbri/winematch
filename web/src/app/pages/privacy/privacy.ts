import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiCard, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';

/**
 * The privacy policy, open without an account. It describes what the code does today; the data controller's
 * identity and contact, the server location and the age check provider are still open points (docs/PIANO.md): the
 * page must be completed before the public launch.
 */
@Component({
  selector: 'app-privacy',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard],
  templateUrl: './privacy.html',
  styleUrl: './privacy.scss',
})
export class Privacy {}
