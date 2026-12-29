import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { DrinkCategory, LabelMatches } from '../../core/api/api.models';
import { CatalogApi } from '../../core/api/catalog.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { LabelReader } from '../../core/ocr/label-reader';
import { testDrink } from '../../core/test-data';
import { Scan } from './scan';

class FakeReader {
  text = 'TENUTA SAN GUIDO\nSASSICAIA\n2018';

  read(_photo: Blob, progress: (percent: number) => void): Promise<string> {
    progress(50);
    return Promise.resolve(this.text);
  }
}

class FakeCatalogApi {
  searched: { text: string; category: DrinkCategory | null }[] = [];
  result: LabelMatches = { items: [{ drink: { ...testDrink('d1'), name: 'Sassicaia' }, score: 100 }], vintage: 2018, abv: 14 };

  matchLabel(text: string, category: DrinkCategory | null): Promise<LabelMatches> {
    this.searched.push({ text, category });
    return Promise.resolve(this.result);
  }
}

class FakeProfilesApi {
  added: string[] = [];

  add(drinkId: string): Promise<unknown> {
    this.added.push(drinkId);
    return Promise.resolve({});
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

function setup(reader = new FakeReader(), catalog = new FakeCatalogApi()) {
  const profiles = new FakeProfilesApi();
  TestBed.configureTestingModule({
    providers: [
      provideRouter([]),
      { provide: LabelReader, useValue: reader },
      { provide: CatalogApi, useValue: catalog },
      { provide: ProfilesApi, useValue: profiles },
    ],
  });
  const fixture = TestBed.createComponent(Scan);
  fixture.detectChanges();
  const page = fixture.componentInstance as unknown as { picked(photo: File): Promise<void> };
  return { fixture, page, catalog, profiles };
}

function button(element: HTMLElement, text: string): HTMLButtonElement {
  const found = [...element.querySelectorAll('button')].find((b) => b.textContent?.trim() === text);
  if (!found) {
    throw new Error(`No button "${text}"`);
  }
  return found;
}

describe('Scan', () => {
  it('reads the label, searches the catalog and adds the only match to the card', async () => {
    const { fixture, page, catalog, profiles } = setup();

    await page.picked(new File(['x'], 'label.jpg', { type: 'image/jpeg' }));
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(catalog.searched).toEqual([{ text: 'TENUTA SAN GUIDO\nSASSICAIA\n2018', category: 'Wine' }]);
    expect(element.textContent).toContain('Sassicaia');
    expect(element.textContent).toContain('Annata 2018');
    button(element, 'Aggiungi alla scheda').click();
    await settle();
    fixture.detectChanges();
    expect(profiles.added).toEqual(['d1']);
    expect(element.textContent).toContain('Sassicaia è nella tua scheda.');
  });

  it('opens a new post with the drink and the vintage read on the label', async () => {
    const { fixture, page } = setup();
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);

    await page.picked(new File(['x'], 'label.jpg', { type: 'image/jpeg' }));
    fixture.detectChanges();
    button(fixture.nativeElement as HTMLElement, 'Scrivi un post').click();
    await settle();

    expect(navigate).toHaveBeenCalledWith(['/posts/new'], { queryParams: { drinkId: 'd1', vintage: 2018 } });
  });

  it('asks to type the text when the label cannot be read, and searches nothing', async () => {
    const reader = new FakeReader();
    reader.text = '';
    const { fixture, page, catalog } = setup(reader);

    await page.picked(new File(['x'], 'label.jpg', { type: 'image/jpeg' }));
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Non riesco a leggere');
    expect(catalog.searched).toEqual([]);
  });
});
