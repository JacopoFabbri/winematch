import { TestBed } from '@angular/core/testing';
import { TasteEntry } from '../../core/api/api.models';
import { TasteEntryItem } from './taste-entry-item';

const ENTRY: TasteEntry = {
  drink: { id: 'd1', category: 'Wine', name: 'Sassicaia', producer: 'Tenuta San Guido', style: null, country: 'IT', region: null, abv: null, status: 'Approved', listed: true, source: 'Seed', image: null },
  position: 2,
  score: 96,
  note: 'Il mio vino della vita.',
  vintages: [{ year: 2015, score: 97, note: null }],
};

describe('TasteEntryItem', () => {
  it('shows position, name, details, score, note and vintages', () => {
    const fixture = TestBed.createComponent(TasteEntryItem);
    fixture.componentRef.setInput('entry', ENTRY);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('2');
    expect(text).toContain('Sassicaia');
    expect(text).toContain('Tenuta San Guido · IT');
    expect(text).toContain('96/100');
    expect(text).toContain('Il mio vino della vita.');
    expect(text).toContain('2015 · 97');
  });
});
