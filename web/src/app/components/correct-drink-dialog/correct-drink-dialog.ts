import { Component, computed, effect, inject, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiButton, UiDialog, UiField, UiInput } from '@jacopofabbri/ui-kit';
import { Drink, DrinkCategory } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { CATEGORY_SINGULAR } from '../../core/i18n/drink-labels';

/** Admin: corrects name, producer, category and country of a drink in review. Open while {@link drink} is set. */
@Component({
  selector: 'app-correct-drink-dialog',
  imports: [FormsModule, UiDialog, UiField, UiInput, UiButton, UiAlert],
  templateUrl: './correct-drink-dialog.html',
  styleUrl: './correct-drink-dialog.scss',
})
export class CorrectDrinkDialog {
  private readonly catalog = inject(CatalogApi);

  readonly drink = model<Drink | null>(null);
  readonly corrected = output<Drink>();

  protected readonly categories = (Object.keys(CATEGORY_SINGULAR) as DrinkCategory[]).map((value) => ({ value, label: CATEGORY_SINGULAR[value] }));
  protected readonly open = computed(() => this.drink() !== null);
  protected readonly category = signal<DrinkCategory>('Wine');
  protected readonly name = signal('');
  protected readonly producer = signal('');
  protected readonly country = signal('');
  protected readonly fieldErrors = signal<Readonly<Record<string, string>>>({});
  protected readonly error = signal<string | null>(null);
  protected readonly saving = signal(false);

  constructor() {
    effect(() => {
      const drink = this.drink();
      if (drink) {
        this.category.set(drink.category);
        this.name.set(drink.name);
        this.producer.set(drink.producer ?? '');
        this.country.set(drink.country ?? '');
        this.fieldErrors.set({});
        this.error.set(null);
      }
    });
  }

  protected close(): void {
    this.drink.set(null);
  }

  protected async save(): Promise<void> {
    const drink = this.drink();
    if (!drink) {
      return;
    }
    this.saving.set(true);
    this.fieldErrors.set({});
    this.error.set(null);
    try {
      const saved = await this.catalog.correct(drink.id, {
        category: this.category(),
        name: this.name() || null,
        producer: this.producer() || null,
        country: this.country() || null,
      });
      this.corrected.emit(saved);
      this.close();
    } catch (error) {
      this.fieldErrors.set(fieldErrorsOf(error));
      this.error.set(errorMessageOf(error));
    } finally {
      this.saving.set(false);
    }
  }
}
