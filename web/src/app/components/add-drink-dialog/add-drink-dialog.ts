import { Component, computed, inject, input, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiButton, UiDialog, UiEmptyState, UiField, UiInput, UiSearchField } from '@jacopofabbri/ui-kit';
import { Drink, DrinkCategory, MAX_SCORE, MIN_SCORE, TasteEntry } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { CATEGORY_SINGULAR, drinkDetails } from '../../core/i18n/drink-labels';

const DEFAULT_SCORE = 70;

/**
 * Adds a drink of the catalog to the own card: search, choice, score and note. A drink that is missing can be
 * proposed: it stays out of the card until an admin approves it.
 */
@Component({
  selector: 'app-add-drink-dialog',
  imports: [FormsModule, UiDialog, UiSearchField, UiButton, UiField, UiInput, UiAlert, UiEmptyState],
  templateUrl: './add-drink-dialog.html',
  styleUrl: './add-drink-dialog.scss',
})
export class AddDrinkDialog {
  private readonly catalog = inject(CatalogApi);
  private readonly profiles = inject(ProfilesApi);

  readonly open = model(false);
  readonly category = input.required<DrinkCategory>();
  readonly added = output<TasteEntry>();

  protected readonly minScore = MIN_SCORE;
  protected readonly maxScore = MAX_SCORE;
  protected readonly title = computed(() => $localize`:@@addDrink.title:Aggiungi: ${CATEGORY_SINGULAR[this.category()]}:category:`);

  protected readonly query = signal('');
  protected readonly searching = signal(false);
  protected readonly results = signal<readonly Drink[] | null>(null);
  protected readonly selected = signal<Drink | null>(null);
  protected readonly score = signal(DEFAULT_SCORE);
  protected readonly note = signal('');
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected readonly proposing = signal(false);
  protected readonly proposal = signal({ name: '', producer: '', style: '', country: '', region: '' });
  protected readonly proposalErrors = signal<Readonly<Record<string, string>>>({});
  protected readonly proposed = signal<Drink | null>(null);

  protected details(drink: Drink): string {
    return drinkDetails(drink);
  }

  protected async search(text: string): Promise<void> {
    this.searching.set(true);
    this.error.set(null);
    try {
      const page = await this.catalog.search(text.trim(), this.category());
      this.results.set(page.items);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.searching.set(false);
    }
  }

  protected choose(drink: Drink): void {
    this.selected.set(drink);
    this.score.set(DEFAULT_SCORE);
    this.note.set('');
  }

  protected async add(): Promise<void> {
    const drink = this.selected();
    if (!drink) {
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    try {
      const entry = await this.profiles.add(drink.id, { score: this.score(), note: this.note() || null });
      this.added.emit(entry);
      this.reset();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.saving.set(false);
    }
  }

  protected updateProposal(field: 'name' | 'producer' | 'style' | 'country' | 'region', value: string): void {
    this.proposal.update((current) => ({ ...current, [field]: value }));
  }

  protected async propose(): Promise<void> {
    const p = this.proposal();
    this.saving.set(true);
    this.proposalErrors.set({});
    this.error.set(null);
    try {
      const drink = await this.catalog.propose({
        category: this.category(),
        name: p.name || null,
        producer: p.producer || null,
        style: p.style || null,
        country: p.country || null,
        region: p.region || null,
        abv: null,
      });
      this.proposed.set(drink);
      this.proposing.set(false);
    } catch (error) {
      this.proposalErrors.set(fieldErrorsOf(error));
      this.error.set(errorMessageOf(error));
    } finally {
      this.saving.set(false);
    }
  }

  protected reset(): void {
    this.open.set(false);
    this.query.set('');
    this.results.set(null);
    this.selected.set(null);
    this.proposing.set(false);
    this.proposed.set(null);
    this.proposal.set({ name: '', producer: '', style: '', country: '', region: '' });
    this.proposalErrors.set({});
    this.error.set(null);
  }
}
