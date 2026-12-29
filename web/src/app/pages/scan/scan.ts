import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  UiAlert,
  UiButton,
  UiCard,
  UiAvatar,
  UiChip,
  UiChoice,
  UiChoiceCards,
  UiEmptyState,
  UiField,
  UiFileRejection,
  UiImagePicker,
  UiInput,
  UiPage,
  UiPageHeader,
} from '@jacopofabbri/ui-kit';
import { AddDrinkDialog } from '../../components/add-drink-dialog/add-drink-dialog';
import { DRINK_CATEGORIES, DrinkCategory, LABEL_TEXT_MAX, LabelMatch, LabelMatches } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { errorMessage, errorMessageOf } from '../../core/errors/error-messages';
import { CATEGORY_SINGULAR, drinkDetails } from '../../core/i18n/drink-labels';
import { LabelReader } from '../../core/ocr/label-reader';

const DEFAULT_SCORE = 70;
const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];
const MAX_PHOTO_BYTES = 15 * 1024 * 1024;

/**
 * Label scan: a photo of the label, its text read in the browser (editable, because OCR makes mistakes), the drinks
 * of the catalog that match it, and the user's confirmation: add to the card or write a post. A label that matches
 * nothing can be searched or proposed by hand.
 */
@Component({
  selector: 'app-scan',
  imports: [FormsModule, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiAvatar, UiChip, UiChoiceCards, UiEmptyState, UiField, UiImagePicker, UiInput, AddDrinkDialog],
  templateUrl: './scan.html',
  styleUrl: './scan.scss',
})
export class Scan {
  private readonly reader = inject(LabelReader);
  private readonly catalog = inject(CatalogApi);
  private readonly profiles = inject(ProfilesApi);
  private readonly router = inject(Router);

  protected readonly photoTypes = PHOTO_TYPES;
  /** The photo of the label: it goes with a proposal made from here. */
  protected readonly photo = signal<File | null>(null);
  protected readonly maxBytes = MAX_PHOTO_BYTES;
  protected readonly maxText = LABEL_TEXT_MAX;
  protected readonly categoryOptions: readonly UiChoice[] = DRINK_CATEGORIES.map((id) => ({ id, label: CATEGORY_SINGULAR[id] }));

  protected readonly category = signal<DrinkCategory>('Wine');
  protected readonly text = signal('');
  protected readonly progress = signal<number | null>(null);
  protected readonly reading = signal(false);
  protected readonly searching = signal(false);
  protected readonly unreadable = signal(false);
  protected readonly result = signal<LabelMatches | null>(null);
  protected readonly chosen = signal<LabelMatch | null>(null);
  protected readonly adding = signal(false);
  protected readonly manual = signal(false);
  protected readonly notice = signal<string | null>(null);
  protected readonly error = signal<string | null>(null);
  protected readonly canSearch = computed(() => this.text().trim().length > 0 && !this.reading() && !this.searching());

  /** "Annata 2018 · 14% vol": what the label says beyond the name, or null. */
  protected readonly readValues = computed(() => {
    const result = this.result();
    const parts: string[] = [];
    if (result?.vintage) {
      parts.push($localize`:@@scan.vintage:Annata ${result.vintage}:year:`);
    }
    if (result?.abv) {
      parts.push($localize`:@@scan.abv:${result.abv}:abv:% vol`);
    }
    return parts.length ? parts.join(' · ') : null;
  });

  protected details(match: LabelMatch): string {
    return drinkDetails(match.drink);
  }

  protected setCategory(id: string | null): void {
    if (id) {
      this.category.set(id as DrinkCategory);
      this.result.set(null);
      this.chosen.set(null);
    }
  }

  protected async picked(photo: File): Promise<void> {
    this.reset();
    this.photo.set(photo);
    this.reading.set(true);
    this.progress.set(0);
    try {
      const text = await this.reader.read(photo, (percent) => this.progress.set(percent));
      this.text.set(text.slice(0, LABEL_TEXT_MAX));
      this.unreadable.set(text.length === 0);
      if (text.length > 0) {
        await this.search();
      }
    } catch {
      this.unreadable.set(true);
    } finally {
      this.reading.set(false);
      this.progress.set(null);
    }
  }

  protected removed(): void {
    this.reset();
    this.photo.set(null);
    this.text.set('');
  }

  protected rejected(rejection: UiFileRejection): void {
    this.error.set(errorMessage(rejection.reason === 'size' ? 'PHOTO_TOO_LARGE' : 'PHOTO_INVALID'));
  }

  protected async search(): Promise<void> {
    const text = this.text().trim();
    if (!text) {
      return;
    }
    this.searching.set(true);
    this.error.set(null);
    this.chosen.set(null);
    try {
      const result = await this.catalog.matchLabel(text, this.category());
      this.result.set(result);
      if (result.items.length === 1) {
        this.chosen.set(result.items[0]);
      }
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.searching.set(false);
    }
  }

  /** The confirmed drink goes into the own card with a default score, editable later from the card. */
  protected async addToCard(): Promise<void> {
    const match = this.chosen();
    if (!match) {
      return;
    }
    this.adding.set(true);
    this.error.set(null);
    try {
      await this.profiles.add(match.drink.id, { score: DEFAULT_SCORE, note: null });
      this.notice.set($localize`:@@scan.added:${match.drink.name}:drink: è nella tua scheda.`);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.adding.set(false);
    }
  }

  /** A post of the confirmed drink, with the vintage read on the label already filled in. */
  protected async writePost(): Promise<void> {
    const match = this.chosen();
    if (!match) {
      return;
    }
    const vintage = this.result()?.vintage;
    await this.router.navigate(['/posts/new'], { queryParams: { drinkId: match.drink.id, vintage: vintage ?? null } });
  }

  protected onManualAdded(): void {
    this.notice.set($localize`:@@scan.addedManual:La bevanda è nella tua scheda.`);
  }

  private reset(): void {
    this.result.set(null);
    this.chosen.set(null);
    this.unreadable.set(false);
    this.notice.set(null);
    this.error.set(null);
  }
}
