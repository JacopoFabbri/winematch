import { Component, inject, OnInit, signal } from '@angular/core';
import { UiAlert, UiButton, UiCard, UiChip, UiEmptyState, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { Drink } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { errorMessageOf } from '../../core/errors/error-messages';
import { CATEGORY_SINGULAR, drinkDetails } from '../../core/i18n/drink-labels';

/** Admin: the drinks proposed by users, oldest first, to approve or reject. */
@Component({
  selector: 'app-admin-drinks',
  imports: [UiPage, UiPageHeader, UiCard, UiButton, UiChip, UiAlert, UiEmptyState],
  templateUrl: './admin-drinks.html',
  styleUrl: './admin-drinks.scss',
})
export class AdminDrinks implements OnInit {
  private readonly catalog = inject(CatalogApi);

  protected readonly drinks = signal<readonly Drink[] | null>(null);
  protected readonly total = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    await this.load();
  }

  protected category(drink: Drink): string {
    return CATEGORY_SINGULAR[drink.category];
  }

  protected details(drink: Drink): string {
    return [drinkDetails(drink), drink.region].filter((part) => !!part).join(' · ');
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
      const page = await this.catalog.pending();
      this.drinks.set(page.items);
      this.total.set(page.total);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
