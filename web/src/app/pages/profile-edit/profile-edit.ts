import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  UiAlert,
  UiButton,
  UiCard,
  UiChip,
  UiChoice,
  UiChoiceCards,
  UiEmptyState,
  UiField,
  UiInput,
  UiPage,
  UiPageHeader,
  UiSearchField,
} from '@jacopofabbri/ui-kit';
import { DeleteAccountDialog } from '../../components/delete-account-dialog/delete-account-dialog';
import { City, Gender, GENDERS, Place } from '../../core/api/api.models';
import { ProfilesApi } from '../../core/api/profiles.api';
import { AuthService } from '../../core/auth/auth.service';
import { errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { GENDER_LABELS } from '../../core/i18n/drink-labels';
import { LanguageService } from '../../core/i18n/languages';
import { adultLimit } from '../../core/adult-limit';
import { AccountApi } from '../../core/api/account.api';

/** Id of the "not specified" choice: the profile then has no gender. */
const NO_GENDER = 'none';

/**
 * Creates or edits the own profile. The city comes from the OpenStreetMap search (the country with it); the birth
 * date is stored, the others only see the age.
 */
@Component({
  selector: 'app-profile-edit',
  imports: [FormsModule, UiPage, UiPageHeader, UiCard, UiField, UiInput, UiButton, UiAlert, UiChoiceCards, UiSearchField, UiChip, UiEmptyState, DeleteAccountDialog],
  templateUrl: './profile-edit.html',
  styleUrl: './profile-edit.scss',
})
export class ProfileEdit implements OnInit {
  protected readonly deleting = signal(false);
  private readonly profiles = inject(ProfilesApi);
  private readonly account = inject(AccountApi);
  private readonly auth = inject(AuthService);
  private readonly language = inject(LanguageService);
  private readonly router = inject(Router);

  protected readonly genderOptions: readonly UiChoice[] = [
    ...GENDERS.map((g) => ({ id: g, label: GENDER_LABELS[g] })),
    { id: NO_GENDER, label: $localize`:@@profileEdit.noGender:Preferisco non indicarlo` },
  ];

  protected readonly isNew = signal(true);
  protected readonly displayName = signal('');
  protected readonly birthDate = signal('');
  protected readonly gender = signal<string>(NO_GENDER);
  protected readonly city = signal<City | null>(null);
  protected readonly bio = signal('');

  protected readonly cityLabel = $localize`:@@profileEdit.city:Città`;
  protected readonly cityChange = $localize`:@@profileEdit.cityChange:Cambia città`;
  protected readonly cityQuery = signal('');
  protected readonly searching = signal(false);
  protected readonly places = signal<readonly Place[] | null>(null);

  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly fieldErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly title = computed(() =>
    this.isNew() ? $localize`:@@profileEdit.titleNew:Crea il tuo profilo` : $localize`:@@profileEdit.title:Modifica profilo`,
  );
  /** Latest birth date of an adult: the date picker does not offer later days. */
  protected readonly maxBirthDate = adultLimit();

  async ngOnInit(): Promise<void> {
    try {
      const profile = await this.profiles.get('me');
      this.isNew.set(false);
      this.displayName.set(profile.displayName);
      this.birthDate.set(profile.birthDate ?? '');
      this.gender.set(profile.gender ?? NO_GENDER);
      this.city.set(profile.city);
      this.bio.set(profile.bio ?? '');
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.error?.code === 'PROFILE_NOT_FOUND') {
        this.displayName.set(this.auth.displayName());
        // The birth date of the 18+ declaration: the same person, no need to type it again.
        this.birthDate.set((await this.account.ageDeclaration())?.birthDate ?? '');
        return;
      }
      this.error.set(errorMessageOf(error));
    }
  }

  protected setGender(value: string | null): void {
    this.gender.set(value ?? NO_GENDER);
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
    this.city.set(place.city);
    this.places.set(null);
    this.cityQuery.set('');
  }

  protected async save(): Promise<void> {
    this.saving.set(true);
    this.error.set(null);
    this.fieldErrors.set({});
    try {
      await this.profiles.save({
        displayName: this.displayName() || null,
        birthDate: this.birthDate() || null,
        gender: this.gender() === NO_GENDER ? null : (this.gender() as Gender),
        city: this.city(),
        bio: this.bio() || null,
      });
      await this.router.navigateByUrl('/');
    } catch (error) {
      this.fieldErrors.set(fieldErrorsOf(error));
      this.error.set(errorMessageOf(error));
    } finally {
      this.saving.set(false);
    }
  }
}

/** Today minus 18 years, as yyyy-mm-dd. */
