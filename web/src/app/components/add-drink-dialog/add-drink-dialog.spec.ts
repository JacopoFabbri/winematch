import { TestBed } from '@angular/core/testing';
import { Drink, Page, ProposeDrinkRequest } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { testDrink } from '../../core/test-data';
import { AddDrinkDialog } from './add-drink-dialog';

class FakeCatalogApi {
  uploads: [string, Blob][] = [];

  search(): Promise<Page<Drink>> {
    const imported: Drink = { ...testDrink('i1', 'Beer'), name: 'Importata', status: 'Pending', source: 'OpenFoodFacts' };
    return Promise.resolve({ items: [testDrink('a1', 'Beer'), imported], page: 1, pageSize: 20, total: 2 });
  }

  propose(request: ProposeDrinkRequest): Promise<Drink> {
    return Promise.resolve({ ...testDrink('p1', request.category), name: request.name ?? '', status: 'Pending', listed: false, source: 'User' });
  }

  uploadLabel(id: string, file: Blob): Promise<Drink> {
    this.uploads.push([id, file]);
    const image = { url: '/full', thumbUrl: '/thumb', credit: null, license: null, sourceUrl: null };
    return Promise.resolve({ ...testDrink(id, 'Beer'), status: 'Pending', listed: false, source: 'User', image });
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

function button(root: ParentNode, text: string): HTMLButtonElement {
  return [...root.querySelectorAll('button')].find((b) => b.textContent?.includes(text))!;
}

describe('AddDrinkDialog', () => {
  let api: FakeCatalogApi;

  beforeEach(() => {
    api = new FakeCatalogApi();
    TestBed.configureTestingModule({ providers: [{ provide: CatalogApi, useValue: api }, { provide: ProfilesApi, useValue: {} }] });
  });

  it('marks the imported drinks still to be verified', async () => {
    const fixture = TestBed.createComponent(AddDrinkDialog);
    fixture.componentRef.setInput('category', 'Beer');
    fixture.componentRef.setInput('open', true);
    fixture.detectChanges();

    await (fixture.componentInstance as unknown as { search(text: string): Promise<void> }).search('birra');
    fixture.detectChanges();

    const results = [...document.querySelectorAll('.result')];
    expect(results.length).toBe(2);
    expect(results[0].textContent).not.toContain('Da verificare');
    expect(results[1].textContent).toContain('Da verificare');
    fixture.destroy();
  });

  it('attaches the photo of the scan to the proposal', async () => {
    const photo = new File([new Uint8Array([1, 2, 3])], 'label.jpg', { type: 'image/jpeg' });
    const fixture = TestBed.createComponent(AddDrinkDialog);
    fixture.componentRef.setInput('category', 'Beer');
    fixture.componentRef.setInput('labelPhoto', photo);
    fixture.componentRef.setInput('open', true);
    fixture.detectChanges();

    button(document, 'Proponila').click();
    fixture.detectChanges();
    expect(document.body.textContent).toContain("verrà allegata alla proposta");
    button(document, 'Proponi').click();
    await settle();
    fixture.detectChanges();

    expect(api.uploads).toEqual([['p1', photo]]);
    expect(document.body.textContent).toContain('in attesa di approvazione');
    fixture.destroy();
  });
});
