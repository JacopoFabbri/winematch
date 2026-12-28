import { Component, computed, input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiCard, UiChip } from '@jacopofabbri/ui-kit';
import { DRINK_CATEGORIES, DrinkCategory, Profile, TopDrink } from '../../core/api/api.models';
import { CATEGORY_LABELS, GENDER_LABELS } from '../../core/i18n/drink-labels';

interface CategoryTop {
  readonly category: DrinkCategory;
  readonly label: string;
  readonly drinks: readonly TopDrink[];
}

/**
 * The card of a user in the pool and in the likes received: name, age, place, gender, bio and the top of each
 * ranking. Never personal photos. Composition of library components; the actions are projected by the page.
 */
@Component({
  selector: 'app-profile-card',
  imports: [RouterLink, UiCard, UiChip],
  templateUrl: './profile-card.html',
  styleUrl: './profile-card.scss',
})
export class ProfileCard {
  readonly profile = input.required<Profile>();
  readonly top = input.required<readonly TopDrink[]>();
  /** Affinity 0-100 with the viewer; null to hide it. */
  readonly affinity = input<number | null>(null);

  protected readonly subtitle = computed(() => {
    const p = this.profile();
    const parts = [$localize`:@@profile.age:${p.age}:age: anni`, `${p.city.name}, ${p.city.countryCode}`];
    if (p.gender) {
      parts.push(GENDER_LABELS[p.gender]);
    }
    return parts.join(' · ');
  });

  protected readonly categories = computed<readonly CategoryTop[]>(() =>
    DRINK_CATEGORIES.map((category) => ({
      category,
      label: CATEGORY_LABELS[category],
      drinks: this.top().filter((t) => t.drink.category === category),
    })).filter((c) => c.drinks.length > 0),
  );

  protected readonly affinityLabel = computed(() => $localize`:@@card.affinity:Affinità ${this.affinity()}:affinity:%`);
  protected readonly profileLink = computed(() => ['/profile', this.profile().userId]);
  protected readonly emptyCard = $localize`:@@card.empty:Scheda gusti ancora vuota.`;

  protected scoreOf(drink: TopDrink): string {
    return $localize`:@@entry.score:${drink.score}:score:/100`;
  }
}
