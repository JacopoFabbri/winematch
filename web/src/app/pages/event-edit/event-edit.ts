import { Component, OnDestroy, computed, effect, inject, input, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import {
  UiAlert,
  UiButton,
  UiCard,
  UiChoice,
  UiChoiceCards,
  UiCover,
  UiEmptyState,
  UiField,
  UiFileRejection,
  UiImagePicker,
  UiInput,
  UiPage,
  UiPageHeader,
  UiSearchField,
  UiSwitch,
} from '@jacopofabbri/ui-kit';
import { Place } from '../../core/api/api.models';
import { EventsApi } from '../../core/api/events.api';
import { EVENT_DESCRIPTION_MAX, EVENT_TITLE_MAX, EventCity, EventOptions, EventPhoto, EventVisibility, MAX_EVENT_PHOTOS, NO_OPTIONS, SaveEventRequest } from '../../core/api/events.models';
import { ProfilesApi } from '../../core/api/profiles.api';
import { SocialApi } from '../../core/api/social.api';
import { MAX_PHOTO_BYTES, PHOTO_TYPES, Venue } from '../../core/api/social.models';
import { errorMessage, errorMessageOf, fieldErrorsOf } from '../../core/errors/error-messages';
import { fromLocalInput, toLocalInput } from '../../core/i18n/event-labels';
import { LanguageService } from '../../core/i18n/languages';

/** A photo chosen for a new event, with its preview until the event is saved. */
interface ChosenPhoto {
  readonly file: File;
  readonly url: string;
}

/**
 * Creates an event (/events/new) or changes one (/events/:eventId/edit). A new event can start from an Instagram or
 * Facebook link: what its preview says fills the form, the user checks and completes it. The city starts as the one
 * of the profile. New events send their photos with the form; an existing event adds and removes them one by one.
 */
@Component({
  selector: 'app-event-edit',
  imports: [
    FormsModule,
    RouterLink,
    UiPage,
    UiPageHeader,
    UiCard,
    UiButton,
    UiAlert,
    UiChoiceCards,
    UiCover,
    UiEmptyState,
    UiField,
    UiInput,
    UiImagePicker,
    UiSearchField,
    UiSwitch,
  ],
  templateUrl: './event-edit.html',
  styleUrl: './event-edit.scss',
})
export class EventEdit implements OnDestroy {
  private readonly api = inject(EventsApi);
  private readonly profiles = inject(ProfilesApi);
  private readonly social = inject(SocialApi);
  private readonly router = inject(Router);
  private readonly language = inject(LanguageService);
  private readonly picker = viewChild(UiImagePicker);

  /** Absent: a new event. */
  readonly eventId = input<string>();

  protected readonly maxTitle = EVENT_TITLE_MAX;
  protected readonly maxDescription = EVENT_DESCRIPTION_MAX;
  protected readonly maxPhotos = MAX_EVENT_PHOTOS;
  protected readonly maxBytes = MAX_PHOTO_BYTES;
  protected readonly photoTypes = PHOTO_TYPES;
  protected readonly visibilityOptions: readonly UiChoice[] = [
    { id: 'Public', label: $localize`:@@eventEdit.public:Pubblico`, hint: $localize`:@@eventEdit.publicHint:Lo vedono tutti, anche nella pool e nella sezione Eventi.` },
    { id: 'Private', label: $localize`:@@eventEdit.private:Privato`, hint: $localize`:@@eventEdit.privateHint:Lo vedono solo le persone che inviti.` },
  ];

  protected readonly importUrl = signal('');
  protected readonly title = signal('');
  protected readonly description = signal('');
  protected readonly startsAt = signal('');
  protected readonly endsAt = signal('');
  protected readonly visibility = signal<EventVisibility>('Public');
  protected readonly city = signal<EventCity | null>(null);
  protected readonly cityQuery = signal('');
  protected readonly places = signal<readonly Place[] | null>(null);
  protected readonly venue = signal<Venue | null>(null);
  protected readonly venueQuery = signal('');
  protected readonly venues = signal<readonly Venue[] | null>(null);
  protected readonly options = signal<EventOptions>(NO_OPTIONS);
  protected readonly sourceUrl = signal<string | null>(null);
  protected readonly chosen = signal<readonly ChosenPhoto[]>([]);
  protected readonly saved = signal<readonly EventPhoto[]>([]);
  protected readonly loading = signal(false);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly noticeTone = signal<'info' | 'warning'>('info');
  protected readonly fieldErrors = signal<Readonly<Record<string, string>>>({});

  protected readonly isNew = computed(() => !this.eventId());
  protected readonly photoCount = computed(() => (this.isNew() ? this.chosen().length : this.saved().length));
  protected readonly canAddPhoto = computed(() => this.photoCount() < MAX_EVENT_PHOTOS);
  protected readonly canSave = computed(
    () => !this.busy() && !!this.title().trim() && !!this.startsAt() && this.city() !== null && (!this.isNew() || this.chosen().length > 0),
  );

  constructor() {
    effect(() => {
      void this.load(this.eventId());
    });
  }

  ngOnDestroy(): void {
    for (const photo of this.chosen()) {
      URL.revokeObjectURL(photo.url);
    }
  }

  protected setVisibility(value: string | null): void {
    this.visibility.set(value === 'Private' ? 'Private' : 'Public');
  }

  protected setOption(key: keyof EventOptions, value: boolean): void {
    this.options.update((o) => ({ ...o, [key]: value }));
    // The group chat is for who answers "Partecipo": without answers nobody could enter.
    if (!this.options().answers) {
      this.options.update((o) => ({ ...o, groupChat: false }));
    }
  }

  protected placeLabel(place: Place): string {
    return [place.city.name, place.city.region, place.country ?? place.city.countryCode].filter(Boolean).join(', ');
  }

  protected venueDetails(venue: Venue): string {
    return [venue.city, venue.countryCode].filter(Boolean).join(', ');
  }

  protected async searchCities(text: string): Promise<void> {
    await this.run(async () => this.places.set(await this.profiles.searchCities(text.trim(), this.language.current)));
  }

  protected chooseCity(place: Place): void {
    this.city.set({ osmId: place.city.osmId, name: place.city.name, countryCode: place.city.countryCode });
    this.places.set(null);
    this.cityQuery.set('');
  }

  protected async searchVenues(text: string): Promise<void> {
    await this.run(async () => this.venues.set(await this.social.venues(text.trim(), this.language.current)));
  }

  protected chooseVenue(venue: Venue): void {
    this.venue.set(venue);
    this.venues.set(null);
    this.venueQuery.set('');
  }

  /** The preview of the link fills what is still empty; the image becomes the first photo. */
  protected async importLink(): Promise<void> {
    const url = this.importUrl().trim();
    if (!url) {
      return;
    }
    await this.run(async () => {
      const imported = await this.api.import(url);
      this.sourceUrl.set(imported.sourceUrl);
      if (!imported.found) {
        // Common: without a session those sites often answer with their login page.
        this.noticeTone.set('warning');
        this.notice.set(
          $localize`:@@eventEdit.importNothing:Nel link non abbiamo trovato nulla da importare: Instagram e Facebook spesso mostrano i post solo a chi ha fatto l'accesso. Scrivi tu titolo e descrizione e aggiungi una foto; il link resta nell'evento.`,
        );
        return;
      }
      if (imported.title && !this.title().trim()) {
        this.title.set(imported.title);
      }
      if (imported.description && !this.description().trim()) {
        this.description.set(imported.description.slice(0, EVENT_DESCRIPTION_MAX));
      }
      if (imported.imageDataUrl && this.canAddPhoto()) {
        const blob = await (await fetch(imported.imageDataUrl)).blob();
        this.addChosen(new File([blob], 'import.' + (blob.type.split('/')[1] ?? 'jpg'), { type: blob.type }));
      }
      this.noticeTone.set('info');
      this.notice.set($localize`:@@eventEdit.imported:Dati letti dal link: controllali e completa data e luogo.`);
    });
  }

  protected async picked(file: File): Promise<void> {
    const id = this.eventId();
    if (!id) {
      this.addChosen(file);
      this.picker()?.reset();
      return;
    }
    await this.run(async () => {
      try {
        this.saved.set((await this.api.addPhoto(id, file)).photos);
      } finally {
        this.picker()?.reset();
      }
    });
  }

  protected removeChosen(photo: ChosenPhoto): void {
    URL.revokeObjectURL(photo.url);
    this.chosen.update((list) => list.filter((p) => p !== photo));
  }

  protected async removeSaved(photo: EventPhoto): Promise<void> {
    const id = this.eventId();
    if (!id) {
      return;
    }
    await this.run(async () => this.saved.set((await this.api.deletePhoto(id, photo.id)).photos));
  }

  protected rejected(rejection: UiFileRejection): void {
    this.error.set(errorMessage(rejection.reason === 'size' ? 'PHOTO_TOO_LARGE' : 'PHOTO_INVALID'));
  }

  protected async save(): Promise<void> {
    if (!this.canSave()) {
      return;
    }
    this.fieldErrors.set({});
    await this.run(async () => {
      try {
        const id = this.eventId();
        const request = this.request();
        const event = id ? await this.api.update(id, request) : await this.api.create(request, this.chosen().map((p) => p.file));
        await this.router.navigate(['/events', event.id]);
      } catch (error) {
        this.fieldErrors.set(fieldErrorsOf(error));
        throw error;
      }
    });
  }

  private request(): SaveEventRequest {
    const venue = this.venue();
    return {
      title: this.title().trim(),
      description: this.description().trim() || null,
      startsAt: fromLocalInput(this.startsAt()) ?? '',
      endsAt: fromLocalInput(this.endsAt()),
      visibility: this.visibility(),
      city: this.city(),
      place: venue ? { id: venue.id, name: venue.name, city: venue.city, countryCode: venue.countryCode, latitude: venue.latitude, longitude: venue.longitude } : null,
      options: this.options(),
      sourceUrl: this.sourceUrl(),
    };
  }

  private addChosen(file: File): void {
    if (this.chosen().length < MAX_EVENT_PHOTOS) {
      this.chosen.update((list) => [...list, { file, url: URL.createObjectURL(file) }]);
    }
  }

  private async load(eventId: string | undefined): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      if (eventId) {
        const e = await this.api.get(eventId);
        this.title.set(e.title);
        this.description.set(e.description ?? '');
        this.startsAt.set(toLocalInput(e.startsAt));
        this.endsAt.set(toLocalInput(e.endsAt));
        this.visibility.set(e.visibility);
        this.city.set(e.city);
        this.venue.set(e.place ? { ...e.place, kind: null } : null);
        this.options.set(e.options);
        this.sourceUrl.set(e.sourceUrl);
        this.saved.set(e.photos);
      } else {
        const me = await this.profiles.get('me');
        this.city.set({ osmId: me.city.osmId, name: me.city.name, countryCode: me.city.countryCode });
      }
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  private async run(call: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await call();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
