import { TestBed } from '@angular/core/testing';
import { CorrectDrinkRequest, Drink, LabelImageFailures, Page, ReviewOrigin } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { testDrink } from '../../core/test-data';
import { AdminDrinks } from './admin-drinks';

class FakeCatalogApi {
  origins: ReviewOrigin[] = [];
  requeued = 0;

  failedLabels(): Promise<LabelImageFailures> {
    return Promise.resolve({ count: this.requeued ? 0 : 4 });
  }

  correct(id: string, request: CorrectDrinkRequest): Promise<Drink> {
    return Promise.resolve({ ...testDrink(id), name: request.name! });
  }

  requeueFailedLabels(): Promise<LabelImageFailures> {
    this.requeued++;
    return Promise.resolve({ count: 4 });
  }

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

  it('shows a corrected drink in the queue without reloading it', async () => {
    const api = new FakeCatalogApi();
    TestBed.configureTestingModule({ providers: [{ provide: CatalogApi, useValue: api }] });
    const fixture = TestBed.createComponent(AdminDrinks);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Correggi')!.click();
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const name = document.querySelector<HTMLInputElement>('app-correct-drink-dialog input, .cdk-overlay-container input')!;
    name.value = 'Nome corretto';
    name.dispatchEvent(new Event('input'));
    [...document.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Salva')!.click();
    await settle();
    fixture.detectChanges();

    expect(element.querySelector('.list')!.textContent).toContain('Nome corretto');
    expect(api.origins).toEqual(['User']);
  });

  it('puts the failed label photos back in the queue from the imported tab', async () => {
    const api = new FakeCatalogApi();
    TestBed.configureTestingModule({ providers: [{ provide: CatalogApi, useValue: api }] });
    const fixture = TestBed.createComponent(AdminDrinks);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).not.toContain('Riprova a scaricarle');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Importate')!.click();
    await settle();
    fixture.detectChanges();
    expect(element.textContent).toContain('non scaricate dopo tre tentativi: 4');

    [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Riprova a scaricarle')!.click();
    await settle();
    fixture.detectChanges();

    expect(api.requeued).toBe(1);
    expect(element.textContent).toContain('Foto rimesse in coda: 4');
    expect(element.textContent).not.toContain('Riprova a scaricarle');
  });
});
