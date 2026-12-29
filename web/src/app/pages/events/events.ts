import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiField, UiInput, UiPage, UiPageHeader, UiSearchField, UiSkeleton } from '@jacopofabbri/ui-kit';
import { EventCard } from '../../components/event-card/event-card';
import { Place } from '../../core/api/api.models';
import { EventsApi } from '../../core/api/events.api';
import { EventCursor, EventSearch, WineEvent } from '../../core/api/events.models';
import { ProfilesApi } from '../../core/api/profiles.api';
import { errorMessageOf } from '../../core/errors/error-messages';
import { countryName } from '../../core/i18n/countries';
import { LanguageService } from '../../core/i18n/languages';

/**
 * The upcoming public events, soonest first, by city or by country and between two dates. The page starts from the
 * country of the user's profile; a city narrows it, "Tutto il paese" widens it again.
 */
@Component({
  selector: 'app-events',
  imports: [FormsModule, RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiField, UiInput, UiSearchField, UiSkeleton, EventCard],
  templateUrl: './events.html',
  styleUrl: './events.scss',
})
export class Events implements OnInit {
  private readonly api = inject(EventsApi);
  private readonly profiles = inject(ProfilesApi);
  private readonly language = inject(LanguageService);

  protected readonly countryCode = signal<string | null>(null);
  protected readonly cityOsmId = signal<string | null>(null);
  protected readonly cityName = signal<string | null>(null);
  protected readonly from = signal('');
  protected readonly to = signal('');
  protected readonly cityQuery = signal('');
  protected readonly places = signal<readonly Place[] | null>(null);
  protected readonly events = signal<readonly WineEvent[]>([]);
  protected readonly next = signal<EventCursor | null>(null);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);

  async ngOnInit(): Promise<void> {
    try {
      const me = await this.profiles.get('me');
      this.countryCode.set(me.city.countryCode);
    } catch {
      // Without a profile the search covers every country.
    }
    await this.search();
    this.loading.set(false);
  }

  protected where(): string {
    const country = this.countryCode();
    return this.cityName() ?? (country ? countryName(country, this.language.current) : $localize`:@@events.everywhere:Tutto il mondo`);
  }

  protected placeLabel(place: Place): string {
    return [place.city.name, place.city.region, place.country ?? place.city.countryCode].filter(Boolean).join(', ');
  }

  protected async searchCities(text: string): Promise<void> {
    await this.run(async () => this.places.set(await this.profiles.searchCities(text.trim(), this.language.current)));
  }

  protected async chooseCity(place: Place): Promise<void> {
    this.cityOsmId.set(place.city.osmId);
    this.cityName.set(place.city.name);
    this.countryCode.set(place.city.countryCode);
    this.places.set(null);
    this.cityQuery.set('');
    await this.search();
  }

  protected async wholeCountry(): Promise<void> {
    this.cityOsmId.set(null);
    this.cityName.set(null);
    await this.search();
  }

  protected async everywhere(): Promise<void> {
    this.countryCode.set(null);
    await this.wholeCountry();
  }

  protected async search(): Promise<void> {
    await this.run(async () => {
      const page = await this.api.search(this.filters(), null);
      this.events.set(page.items);
      this.next.set(page.next);
    });
  }

  protected async loadMore(): Promise<void> {
    await this.run(async () => {
      const page = await this.api.search(this.filters(), this.next());
      this.events.update((list) => [...list, ...page.items]);
      this.next.set(page.next);
    });
  }

  private filters(): EventSearch {
    return { countryCode: this.countryCode(), cityOsmId: this.cityOsmId(), from: this.from() || null, to: this.to() || null };
  }

  private async run(call: () => Promise<void>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await call();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }
}
