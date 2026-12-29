import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiAvatar, UiButton, UiChip, UiDialog, UiEmptyState, UiField, UiFileRejection, UiImagePicker, UiInput, UiSearchField } from '@jacopofabbri/ui-kit';
import { Drink, DrinkCategory, MAX_SCORE, MIN_SCORE, TasteEntry } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { errorMessage, errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { DrinkPhotoCredit } from '../drink-photo-credit/drink-photo-credit';
import { CATEGORY_SINGULAR, drinkDetails } from '../../core/i18n/drink-labels';

const DEFAULT_SCORE = 70;
const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_PHOTO_BYTES = 15 * 1024 * 1024;

/**
 * Adds a drink of the catalog to the own card: search, choice, score and note. The search shows the listed drinks:
 * approved, or imported from an open source and still to be verified. A drink that is missing can be proposed, with
 * a photo of its label (the one of the scan, or picked here): it stays out of the cards until an admin approves it.
 * Opened with a drink already chosen (the catalog page), it starts from score and note.
 */
@Component({
  selector: 'app-add-drink-dialog',
  imports: [FormsModule, UiDialog, UiSearchField, UiButton, UiField, UiInput, UiAlert, UiEmptyState, UiAvatar, UiChip, UiImagePicker, DrinkPhotoCredit],
  templateUrl: './add-drink-dialog.html',
  styleUrl: './add-drink-dialog.scss',
})
export class AddDrinkDialog {
  private readonly catalog = inject(CatalogApi);
  private readonly profiles = inject(ProfilesApi);

  readonly open = model(false);
  readonly category = input.required<DrinkCategory>();
  /** The photo of the label taken in the scan: it goes with the proposal. */
  readonly labelPhoto = input<File | null>(null);
  /** A drink already chosen elsewhere: the dialog skips the search, and "Indietro" closes it. */
  readonly drink = input<Drink | null>(null);
  readonly added = output<TasteEntry>();

  protected readonly photoTypes = PHOTO_TYPES;
  protected readonly maxPhotoBytes = MAX_PHOTO_BYTES;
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
  protected readonly uploading = signal(false);

  constructor() {
    effect(() => {
      const chosen = this.drink();
      if (this.open() && chosen) {
        this.choose(chosen);
      }
    });
  }

  /** Back from score and note: to the search, or out when the drink came already chosen. */
  protected back(): void {
    if (this.drink()) {
      this.reset();
      return;
    }
    this.selected.set(null);
  }

  protected details(drink: Drink): string {
    return drinkDetails(drink);
  }

  protected toVerify(drink: Drink): boolean {
    return drink.status !== 'Approved';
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
      const photo = this.labelPhoto();
      if (photo) {
        await this.uploadLabel(photo);
      }
    } catch (error) {
      this.proposalErrors.set(fieldErrorsOf(error));
      this.error.set(errorMessageOf(error));
    } finally {
      this.saving.set(false);
    }
  }

  protected async uploadLabel(file: File): Promise<void> {
    const drink = this.proposed();
    if (!drink) {
      return;
    }
    this.uploading.set(true);
    this.error.set(null);
    try {
      this.proposed.set(await this.catalog.uploadLabel(drink.id, file));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.uploading.set(false);
    }
  }

  protected labelRejected(rejection: UiFileRejection): void {
    this.error.set(errorMessage(rejection.reason === 'size' ? 'PHOTO_TOO_LARGE' : 'PHOTO_INVALID'));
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
