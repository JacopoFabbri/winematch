import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  UiAlert,
  UiButton,
  UiCard,
  UiEmptyState,
  UiField,
  UiFileRejection,
  UiImagePicker,
  UiInput,
  UiPage,
  UiPageHeader,
  UiSearchField,
} from '@jacopofabbri/ui-kit';
import { Drink, MAX_SCORE, MIN_SCORE } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { SocialApi } from '../../core/api/social.api';
import { FollowUser, MAX_PHOTO_BYTES, MAX_TAGS, MIN_VINTAGE, PHOTO_TYPES, POST_TEXT_MAX, Venue } from '../../core/api/social.models';
import { errorMessage, errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { drinkDetails } from '../../core/i18n/drink-labels';
import { LanguageService } from '../../core/i18n/languages';

/**
 * A new tasting post: a drink of the catalog, exactly one photo, and optionally vintage, score, text, a venue from
 * OpenStreetMap and tags of mutual follows. The post does not change the taste card.
 */
@Component({
  selector: 'app-post-new',
  imports: [FormsModule, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiField, UiInput, UiSearchField, UiImagePicker],
  templateUrl: './post-new.html',
  styleUrl: './post-new.scss',
})
export class PostNew implements OnInit {
  private readonly catalog = inject(CatalogApi);
  private readonly api = inject(SocialApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);

  /** From a label scan (query string): the drink already chosen and the vintage read on the label. */
  readonly drinkId = input<string | undefined>(undefined);
  readonly vintageParam = input<string | undefined>(undefined, { alias: 'vintage' });

  protected readonly minScore = MIN_SCORE;
  protected readonly maxScore = MAX_SCORE;
  protected readonly minVintage = MIN_VINTAGE;
  protected readonly maxVintage = new Date().getFullYear();
  protected readonly maxText = POST_TEXT_MAX;
  protected readonly maxBytes = MAX_PHOTO_BYTES;
  protected readonly photoTypes = PHOTO_TYPES;

  protected readonly drinkQuery = signal('');
  protected readonly drinks = signal<readonly Drink[] | null>(null);
  protected readonly drink = signal<Drink | null>(null);
  protected readonly vintage = signal<number | null>(null);
  protected readonly score = signal<number | null>(null);
  protected readonly text = signal('');
  protected readonly venueQuery = signal('');
  protected readonly venues = signal<readonly Venue[] | null>(null);
  protected readonly venue = signal<Venue | null>(null);
  protected readonly mutuals = signal<readonly FollowUser[]>([]);
  protected readonly tagged = signal<ReadonlySet<string>>(new Set());
  protected readonly photo = signal<File | null>(null);
  protected readonly searching = signal(false);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly fieldErrors = signal<Readonly<Record<string, string>>>({});
  protected readonly canSave = computed(() => this.drink() !== null && this.photo() !== null && !this.saving());

  async ngOnInit(): Promise<void> {
    await this.prefill();
    try {
      this.mutuals.set(await this.api.mutuals());
    } catch {
      // Tags are optional: without the list the post can still be written.
    }
  }

  protected details(drink: Drink): string {
    return drinkDetails(drink);
  }

  protected async searchDrinks(text: string): Promise<void> {
    await this.searchWith(async () => this.drinks.set((await this.catalog.search(text.trim(), null)).items));
  }

  protected async searchVenues(text: string): Promise<void> {
    await this.searchWith(async () => this.venues.set(await this.api.venues(text.trim(), this.language.current)));
  }

  protected venueDetails(venue: Venue): string {
    return [venue.city, venue.countryCode].filter(Boolean).join(', ');
  }

  protected isTagged(user: FollowUser): boolean {
    return this.tagged().has(user.userId);
  }

  protected toggleTag(user: FollowUser): void {
    const next = new Set(this.tagged());
    if (next.has(user.userId)) {
      next.delete(user.userId);
    } else if (next.size < MAX_TAGS) {
      next.add(user.userId);
    }
    this.tagged.set(next);
  }

  protected rejected(rejection: UiFileRejection): void {
    this.error.set(errorMessage(rejection.reason === 'size' ? 'PHOTO_TOO_LARGE' : 'PHOTO_INVALID'));
  }

  protected async save(): Promise<void> {
    const drink = this.drink();
    const photo = this.photo();
    if (!drink || !photo) {
      return;
    }
    this.saving.set(true);
    this.error.set(null);
    this.fieldErrors.set({});
    try {
      const venue = this.venue();
      const post = await this.api.createPost(
        {
          drinkId: drink.id,
          vintage: this.vintage() || null,
          score: this.score() || null,
          text: this.text().trim() || null,
          place: venue ? { id: venue.id, name: venue.name, city: venue.city, countryCode: venue.countryCode, latitude: venue.latitude, longitude: venue.longitude } : null,
          taggedUserIds: [...this.tagged()],
        },
        photo,
      );
      await this.router.navigate(['/posts', post.id]);
    } catch (error) {
      this.error.set(errorMessageOf(error));
      this.fieldErrors.set(fieldErrorsOf(error));
    } finally {
      this.saving.set(false);
    }
  }

  private async prefill(): Promise<void> {
    const vintage = Number(this.vintageParam());
    if (Number.isInteger(vintage) && vintage >= MIN_VINTAGE && vintage <= this.maxVintage) {
      this.vintage.set(vintage);
    }
    const drinkId = this.drinkId();
    if (!drinkId) {
      return;
    }
    try {
      this.drink.set(await this.catalog.get(drinkId));
    } catch {
      // A drink that is gone is chosen again by hand.
    }
  }

  private async searchWith(call: () => Promise<void>): Promise<void> {
    this.searching.set(true);
    this.error.set(null);
    try {
      await call();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.searching.set(false);
    }
  }
}
