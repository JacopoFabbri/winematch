import { Component, computed, input } from '@angular/core';
import { Drink } from '../../core/api/api.models';

/**
 * Who took the label photo of a drink copied from an open source, with its licence and a link to the page: the
 * licences of Open Food Facts and Wikimedia Commons ask for it. Nothing for the photos uploaded by our users.
 */
@Component({
  selector: 'app-drink-photo-credit',
  templateUrl: './drink-photo-credit.html',
})
export class DrinkPhotoCredit {
  readonly drink = input.required<Drink>();

  protected readonly image = computed(() => {
    const image = this.drink().image;
    return image?.license ? image : null;
  });

  protected readonly author = computed(() => {
    const image = this.image();
    if (image?.credit) {
      return image.credit;
    }
    return this.drink().source === 'OpenFoodFacts' ? 'Open Food Facts' : 'Wikimedia Commons';
  });
}
