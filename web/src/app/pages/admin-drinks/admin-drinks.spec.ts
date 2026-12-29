import { TestBed } from '@angular/core/testing';
import { Drink, Page, ReviewOrigin } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { testDrink } from '../../core/test-data';
import { AdminDrinks } from './admin-drinks';

class FakeCatalogApi {
  origins: ReviewOrigin[] = [];

  pending(origin: ReviewOrigin): Promise<Page<Drink>> {
    this.origins.push(origin);
    const drink: Drink =
      origin === 'User'
        ? { ...testDrink('u1'), name: 'Proposta', status: 'Pending', listed: false, source: 'User' }
        : {
            ...testDrink('i1'),
            name: 'Importata',
            status: 'Pending',
            listed: true,
            source: 'Wikidata',
            image: { url: '/full', thumbUrl: '/thumb', credit: 'Jan', license: 'CC BY-SA 4.0', sourceUrl: 'https://commons.wikimedia.org/wiki/File:X.jpg' },
          };
    return Promise.resolve({ items: [drink], page: 1, pageSize: 20, total: 1 });
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('AdminDrinks', () => {
  it('shows the proposals first, then the imported drinks with their source and photo credit', async () => {
    const api = new FakeCatalogApi();
    TestBed.configureTestingModule({ providers: [{ provide: CatalogApi, useValue: api }] });
    const fixture = TestBed.createComponent(AdminDrinks);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Proposta');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Importate')!.click();
    await settle();
    fixture.detectChanges();

    expect(api.origins).toEqual(['User', 'Import']);
    expect(element.textContent).toContain('Importata');
    expect(element.textContent).toContain('Da Wikidata');
    expect(element.textContent).toContain('già visibile nella ricerca');
    expect(element.textContent).toContain('Foto: Jan (CC BY-SA 4.0)');
    expect(element.querySelector('a[href="https://commons.wikimedia.org/wiki/File:X.jpg"]')).not.toBeNull();
  });
});
