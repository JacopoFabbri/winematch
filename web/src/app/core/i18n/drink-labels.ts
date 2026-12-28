import { DrinkCategory, DrinkStatus, Gender } from '../api/api.models';

/** Names of the categories, in the language of the build. */
export const CATEGORY_LABELS: Readonly<Record<DrinkCategory, string>> = {
  Wine: $localize`:@@category.wine:Vini`,
  Beer: $localize`:@@category.beer:Birre`,
  Amaro: $localize`:@@category.amaro:Amari`,
};

/** Singular, for a single drink. */
export const CATEGORY_SINGULAR: Readonly<Record<DrinkCategory, string>> = {
  Wine: $localize`:@@category.wine.one:Vino`,
  Beer: $localize`:@@category.beer.one:Birra`,
  Amaro: $localize`:@@category.amaro.one:Amaro`,
};

export const STATUS_LABELS: Readonly<Record<DrinkStatus, string>> = {
  Approved: $localize`:@@drinkStatus.approved:Approvata`,
  Pending: $localize`:@@drinkStatus.pending:In attesa di approvazione`,
  Rejected: $localize`:@@drinkStatus.rejected:Rifiutata`,
};

export const GENDER_LABELS: Readonly<Record<Gender, string>> = {
  Man: $localize`:@@gender.man:Uomo`,
  Woman: $localize`:@@gender.woman:Donna`,
  NonBinary: $localize`:@@gender.nonBinary:Non binario`,
};

/** "Producer · Style · IT": the line under a drink name, without the empty parts. */
export function drinkDetails(drink: { producer: string | null; style: string | null; country: string | null }): string {
  return [drink.producer, drink.style, drink.country].filter((part) => !!part).join(' · ');
}
