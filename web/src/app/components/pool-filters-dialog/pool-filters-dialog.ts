import { Component, computed, effect, inject, input, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiButton, UiChip, UiDialog, UiEmptyState, UiField, UiInput, UiSearchField, UiSwitch } from '@jacopofabbri/ui-kit';
import { Gender, GENDERS, MAX_AGE, MIN_AGE, Place, PoolSettings } from '../../core/api/api.models';
import { PoolApi } from '../../core/api/pool.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { countries } from '../../core/i18n/countries';
import { GENDER_LABELS } from '../../core/i18n/drink-labels';
import { LanguageService } from '../../core/i18n/languages';

const ALL = '';
const MIX_STEP = 10;

/**
 * The filters of the pool, saved as the user's defaults: country and city (OpenStreetMap search), age range,
 * genders, and the share of similar cards against the different ones.
 */
@Component({
  selector: 'app-pool-filters-dialog',
  imports: [FormsModule, UiDialog, UiField, UiInput, UiButton, UiAlert, UiSwitch, UiSearchField, UiChip, UiEmptyState],
  templateUrl: './pool-filters-dialog.html',
  styleUrl: './pool-filters-dialog.scss',
})
export class PoolFiltersDialog {
  private readonly pool = inject(PoolApi);
  private readonly profiles = inject(ProfilesApi);
  private readonly language = inject(LanguageService);

  readonly open = model(false);
  readonly settings = input.required<PoolSettings>();
  readonly saved = output<PoolSettings>();

  protected readonly title = $localize`:@@filters.title:Filtri della pool`;
  protected readonly cityLabel = $localize`:@@filters.city:Città (facoltativa)`;
  protected readonly countries = countries(this.language.current);
  protected readonly all = ALL;
  protected readonly minAge = MIN_AGE;
  protected readonly maxAge = MAX_AGE;
  protected readonly mixStep = MIX_STEP;
  protected readonly genders = GENDERS;
  protected readonly genderLabels = GENDER_LABELS;

  protected readonly country = signal(ALL);
  protected readonly cityOsmId = signal<string | null>(null);
  protected readonly cityName = signal<string | null>(null);
  protected readonly from = signal(MIN_AGE);
  protected readonly to = signal(MAX_AGE);
  protected readonly chosenGenders = signal<readonly Gender[]>([]);
  protected readonly similar = signal(70);

  protected readonly cityQuery = signal('');
  protected readonly searching = signal(false);
  protected readonly places = signal<readonly Place[] | null>(null);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly fieldErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly mixLabel = computed(
    () => $localize`:@@filters.mix:Simili ${this.similar()}:similar:% · Diversi ${100 - this.similar()}:different:%`,
  );

  constructor() {
    // Every opening starts from the saved values.
    effect(() => {
      if (this.open()) {
        this.reset(this.settings());
      }
    });
  }

  protected isChosen(gender: Gender): boolean {
    return this.chosenGenders().includes(gender);
  }

  protected toggleGender(gender: Gender, on: boolean): void {
    this.chosenGenders.update((list) => (on ? [...list.filter((g) => g !== gender), gender] : list.filter((g) => g !== gender)));
  }

  protected chooseCountry(code: string): void {
    this.country.set(code);
    this.clearCity();
  }

  protected clearCity(): void {
    this.cityOsmId.set(null);
    this.cityName.set(null);
  }

  protected placeLabel(place: Place): string {
    return [place.city.name, place.city.region, place.country ?? place.city.countryCode].filter((part) => !!part).join(', ');
  }

  protected async searchCities(text: string): Promise<void> {
    this.searching.set(true);
    this.error.set(null);
    try {
      this.places.set(await this.profiles.searchCities(text.trim(), this.language.current));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.searching.set(false);
    }
  }

  protected chooseCity(place: Place): void {
    this.cityOsmId.set(place.city.osmId);
    this.cityName.set(place.city.name);
    this.country.set(place.city.countryCode);
    this.places.set(null);
    this.cityQuery.set('');
  }

  protected async save(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    this.fieldErrors.set({});
    try {
      const saved = await this.pool.saveSettings({
        countryCode: this.country() || null,
        cityOsmId: this.cityOsmId(),
        cityName: this.cityName(),
        minAge: Number(this.from()),
        maxAge: Number(this.to()),
        genders: this.chosenGenders(),
        similarPercent: Number(this.similar()),
      });
      this.saved.emit(saved);
      this.open.set(false);
    } catch (error) {
      this.error.set(errorMessageOf(error));
      this.fieldErrors.set(fieldErrorsOf(error));
    } finally {
      this.saving.set(false);
    }
  }

  private reset(settings: PoolSettings): void {
    this.country.set(settings.countryCode ?? ALL);
    this.cityOsmId.set(settings.cityOsmId);
    this.cityName.set(settings.cityName);
    this.from.set(settings.minAge);
    this.to.set(settings.maxAge);
    this.chosenGenders.set(settings.genders);
    this.similar.set(settings.similarPercent);
    this.places.set(null);
    this.cityQuery.set('');
    this.error.set(null);
    this.fieldErrors.set({});
  }
}
