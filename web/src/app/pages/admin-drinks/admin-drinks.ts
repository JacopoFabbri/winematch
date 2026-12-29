import { Component, inject, OnInit, signal } from '@angular/core';
import { UiAlert, UiAvatar, UiButton, UiCard, UiChip, UiEmptyState, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { Drink, ReviewOrigin } from '../../core/api/api.models';
import { CorrectDrinkDialog } from '../../components/correct-drink-dialog/correct-drink-dialog';
import { DrinkPhotoCredit } from '../../components/drink-photo-credit/drink-photo-credit';
import { CatalogApi } from '../../core/api/catalog.api';
import { errorMessageOf } from '../../core/errors/error-messages';
import { CATEGORY_SINGULAR, drinkDetails } from '../../core/i18n/drink-labels';

/**
 * Admin: the drinks to correct, approve or reject, oldest first, in two queues: the proposals of users and the drinks imported
 * from Open Food Facts and Wikidata (those already complete are in the search meanwhile, marked as to be verified).
 */
@Component({
  selector: 'app-admin-drinks',
  imports: [UiPage, UiPageHeader, UiCard, UiButton, UiChip, UiAlert, UiEmptyState, UiAvatar, DrinkPhotoCredit, CorrectDrinkDialog],
  templateUrl: './admin-drinks.html',
  styleUrl: './admin-drinks.scss',
})
export class AdminDrinks implements OnInit {
  private readonly catalog = inject(CatalogApi);

  protected readonly origin = signal<ReviewOrigin>('User');
  protected readonly drinks = signal<readonly Drink[] | null>(null);
  protected readonly failedLabels = signal<number | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly correcting = signal<Drink | null>(null);
  protected readonly total = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  protected async show(origin: ReviewOrigin): Promise<void> {
    if (origin === this.origin()) {
      return;
    }
    this.origin.set(origin);
    this.drinks.set(null);
    await this.load();
  }

  protected async requeueFailedLabels(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      const result = await this.catalog.requeueFailedLabels();
      this.notice.set($localize`:@@adminDrinks.requeued:Foto rimesse in coda: ${result.count}:count:. Il download riparte entro pochi minuti.`);
      this.failedLabels.set(0);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected sourceName(drink: Drink): string {
    return drink.source === 'OpenFoodFacts' ? 'Open Food Facts' : drink.source === 'Wikidata' ? 'Wikidata' : '';
  }

  protected category(drink: Drink): string {
    return CATEGORY_SINGULAR[drink.category];
  }

  protected details(drink: Drink): string {
    return [drinkDetails(drink), drink.region].filter((part) => !!part).join(' · ');
  }

  protected replace(corrected: Drink): void {
    this.drinks.update((list) => list?.map((drink) => (drink.id === corrected.id ? corrected : drink)) ?? null);
  }

  protected async review(drink: Drink, decision: 'Approve' | 'Reject'): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.catalog.review(drink.id, decision);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
    await this.load();
  }

  private async load(): Promise<void> {
    try {
      const page = await this.catalog.pending(this.origin());
      this.drinks.set(page.items);
      this.total.set(page.total);
      if (this.origin() === 'Import') {
        this.failedLabels.set((await this.catalog.failedLabels()).count);
      }
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
