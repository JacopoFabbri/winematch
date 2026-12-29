import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { CorrectDrinkRequest, Drink } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { testDrink } from '../../core/test-data';
import { CorrectDrinkDialog } from './correct-drink-dialog';

class FakeCatalogApi {
  requests: CorrectDrinkRequest[] = [];
  fail: HttpErrorResponse | null = null;

  correct(id: string, request: CorrectDrinkRequest): Promise<Drink> {
    this.requests.push(request);
    return this.fail ? Promise.reject(this.fail) : Promise.resolve({ ...testDrink(id), name: request.name! });
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

async function setup(api: FakeCatalogApi) {
  TestBed.configureTestingModule({ providers: [{ provide: CatalogApi, useValue: api }] });
  const fixture = TestBed.createComponent(CorrectDrinkDialog);
  const emitted: Drink[] = [];
  fixture.componentInstance.corrected.subscribe((drink) => emitted.push(drink));
  fixture.componentRef.setInput('drink', { ...testDrink('d1', 'Beer'), name: 'peroni birra 33', producer: 'Peroni' });
  const refresh = async () => {
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
  };
  await refresh();
  return { fixture, emitted, refresh };
}

function save(): void {
  [...document.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Salva')!.click();
}

describe('CorrectDrinkDialog', () => {
  it('starts from the drink and sends the corrected fields', async () => {
    const api = new FakeCatalogApi();
    const { fixture, emitted, refresh } = await setup(api);
    const name = document.querySelector('input')!;
    expect(name.value).toBe('peroni birra 33');

    name.value = 'Peroni';
    name.dispatchEvent(new Event('input'));
    save();
    await refresh();

    expect(api.requests).toEqual([{ category: 'Beer', name: 'Peroni', producer: 'Peroni', country: 'IT' }]);
    expect(emitted.map((d) => d.name)).toEqual(['Peroni']);
    expect(fixture.componentInstance.drink()).toBeNull();
  });

  it('stays open with the reason when the category is in use', async () => {
    const api = new FakeCatalogApi();
    api.fail = new HttpErrorResponse({ status: 409, error: { code: 'DRINK_CATEGORY_IN_USE' } });
    const { fixture, emitted, refresh } = await setup(api);

    save();
    await refresh();

    expect(emitted).toEqual([]);
    expect(fixture.componentInstance.drink()).not.toBeNull();
    expect(document.body.textContent).toContain('la categoria non si può più cambiare');
  });
});
