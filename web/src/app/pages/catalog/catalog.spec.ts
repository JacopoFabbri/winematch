import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { Drink, DrinkCategory, Page } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { testDrink } from '../../core/test-data';
import { Catalog } from './catalog';

class FakeCatalogApi {
  calls: [string, DrinkCategory | null, number][] = [];

  search(text: string, category: DrinkCategory | null, page = 1): Promise<Page<Drink>> {
    this.calls.push([text, category, page]);
    const imported: Drink = { ...testDrink(`i${page}`, 'Wine'), name: 'Importata', status: 'Pending', source: 'Wikidata' };
    return Promise.resolve({ items: [testDrink(`a${page}`, 'Wine'), imported], page, pageSize: 2, total: 3 });
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

function button(root: ParentNode, text: string): HTMLButtonElement {
  return [...root.querySelectorAll('button')].find((b) => b.textContent?.trim().startsWith(text))!;
}

describe('Catalog', () => {
  let api: FakeCatalogApi;

  beforeEach(() => {
    api = new FakeCatalogApi();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'catalog', component: Catalog }]),
        { provide: CatalogApi, useValue: api },
        { provide: ProfilesApi, useValue: {} },
      ],
    });
  });

  async function open(url: string): Promise<{ harness: RouterTestingHarness; element: HTMLElement }> {
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(url);
    await settle();
    harness.detectChanges();
    return { harness, element: harness.routeNativeElement! };
  }

  it('starts from the search and the category in the address, and marks the drinks still to verify', async () => {
    const { element } = await open('/catalog?q=barolo&category=Wine');

    expect(api.calls).toEqual([['barolo', 'Wine', 1]]);
    expect(button(element, 'Vini').getAttribute('aria-pressed')).toBe('true');
    expect(element.querySelectorAll('.drink').length).toBe(2);
    expect(element.querySelectorAll('.drink ui-chip').length).toBe(1);
    expect(element.textContent).toContain('3 bevande');
  });

  it('reloads from the first page on another category and keeps it in the address', async () => {
    const { harness, element } = await open('/catalog');
    button(element, 'Birre').click();
    await settle();
    harness.detectChanges();

    expect(api.calls.at(-1)).toEqual(['', 'Beer', 1]);
    expect(TestBed.inject(Router).url).toBe('/catalog?category=Beer');
  });

  it('adds the next page under the first, and stops when all are shown', async () => {
    const { harness, element } = await open('/catalog');
    button(element, 'Altre bevande').click();
    await settle();
    harness.detectChanges();

    expect(api.calls.at(-1)).toEqual(['', null, 2]);
    expect(element.querySelectorAll('.drink').length).toBe(4);
    expect(button(element, 'Altre bevande')).toBeUndefined();
  });

  it('opens a drink straight on score and note, to add it to the card', async () => {
    const { harness, element } = await open('/catalog');
    (element.querySelector('.drink') as HTMLButtonElement).click();
    harness.detectChanges();
    await settle();
    harness.detectChanges();

    const dialog = document.querySelector('ui-dialog') ?? element;
    expect(dialog.textContent).toContain('Drink a1');
    expect(button(document.body, 'Aggiungi alla scheda')).toBeDefined();
  });
});
