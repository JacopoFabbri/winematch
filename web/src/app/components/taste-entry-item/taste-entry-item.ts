import { Component, computed, input } from '@angular/core';
import { UiCard, UiChip } from '@jacopofabbri/ui-kit';
import { TasteEntry } from '../../core/api/api.models';
import { drinkDetails } from '../../core/i18n/drink-labels';

/**
 * A drink of a taste card: place in the ranking, name, details, score, note and vintages. Composition of library
 * components; the owner's actions are projected by the page.
 */
@Component({
  selector: 'app-taste-entry-item',
  imports: [UiCard, UiChip],
  templateUrl: './taste-entry-item.html',
  styleUrl: './taste-entry-item.scss',
})
export class TasteEntryItem {
  readonly entry = input.required<TasteEntry>();

  protected readonly details = computed(() => drinkDetails(this.entry().drink));
  protected readonly scoreLabel = computed(() => $localize`:@@entry.score:${this.entry().score}:score:/100`);
  protected readonly vintagesLabel = $localize`:@@entry.vintages:Annate`;
}
