import { Component, OnInit, inject, signal } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { UiAlert, UiAvatar, UiButton, UiCard, UiChip, UiEmptyState, UiPage, UiPageHeader, UiSearchField, UiSkeleton } from '@jacopofabbri/ui-kit';
import { AddDrinkDialog } from '../../components/add-drink-dialog/add-drink-dialog';
import { Drink, DrinkCategory } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { errorMessageOf } from '../../core/errors/error-messages';
import { CATEGORY_LABELS, drinkDetails } from '../../core/i18n/drink-labels';

const CATEGORIES: readonly DrinkCategory[] = ['Wine', 'Beer', 'Amaro'];

/**
 * The catalog to browse: the listed drinks (approved, or imported and complete), in alphabetical order or by
 * relevance to a search, filtered by category. Text and category stay in the address, so "back" returns to the
 * same list. A drink opens the dialog that adds it to the own card.
 */
@Component({
  selector: 'app-catalog',
  imports: [UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiAvatar, UiChip, UiEmptyState, UiSearchField, UiSkeleton, AddDrinkDialog],
  templateUrl: './catalog.html',
  styleUrl: './catalog.scss',
})
export class Catalog implements OnInit {
  private readonly api = inject(CatalogApi);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);

  protected readonly categories = CATEGORIES;
  protected readonly query = signal('');
  protected readonly category = signal<DrinkCategory | null>(null);
  protected readonly drinks = signal<readonly Drink[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(1);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly chosen = signal<Drink | null>(null);
  protected readonly adding = signal(false);
  protected readonly added = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    const params = this.route.snapshot.queryParamMap;
    this.query.set(params.get('q') ?? '');
    this.category.set(categoryOf(params.get('category')));
    await this.load();
  }

  protected categoryLabel(category: DrinkCategory): string {
    return CATEGORY_LABELS[category];
  }

  protected details(drink: Drink): string {
    return drinkDetails(drink);
  }

  protected toVerify(drink: Drink): boolean {
    return drink.status !== 'Approved';
  }

  protected hasMore(): boolean {
    return this.drinks().length < this.total();
  }

  protected async search(text: string): Promise<void> {
    this.query.set(text);
    await this.load();
  }

  protected async selectCategory(category: DrinkCategory | null): Promise<void> {
    this.category.set(category);
    await this.load();
  }

  protected async loadMore(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      const next = await this.api.search(this.query().trim(), this.category(), this.page() + 1);
      this.drinks.update((current) => [...current, ...next.items]);
      this.total.set(next.total);
      this.page.set(next.page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected choose(drink: Drink): void {
    this.added.set(null);
    this.chosen.set(drink);
    this.adding.set(true);
  }

  protected onAdded(): void {
    this.added.set(this.chosen()?.name ?? null);
    this.chosen.set(null);
  }

  /** From the first page, after a new search or category; the address follows without a new history entry. */
  private async load(): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { q: this.query().trim() || null, category: this.category() },
      replaceUrl: true,
    });
    try {
      const first = await this.api.search(this.query().trim(), this.category());
      this.drinks.set(first.items);
      this.total.set(first.total);
      this.page.set(first.page);
    } catch (error) {
      this.drinks.set([]);
      this.total.set(0);
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
      this.busy.set(false);
    }
  }
}

function categoryOf(value: string | null): DrinkCategory | null {
  return CATEGORIES.find((c) => c === value) ?? null;
}
