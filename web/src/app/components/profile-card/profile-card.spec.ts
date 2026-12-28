import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { testDrink, testProfile, testTop } from '../../core/test-data';
import { ProfileCard } from './profile-card';

describe('ProfileCard', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideRouter([])] });
  });

  it('shows name, age, place, gender, bio, affinity and the top grouped by category', () => {
    const fixture = TestBed.createComponent(ProfileCard);
    fixture.componentRef.setInput('profile', testProfile('u1', { displayName: 'Anna', age: 31, gender: 'Woman', bio: 'Amo i rossi.' }));
    fixture.componentRef.setInput('top', [testTop(testDrink('w1'), 1, 95), testTop(testDrink('b1', 'Beer'), 1, 70)]);
    fixture.componentRef.setInput('affinity', 82);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('Anna');
    expect(text).toContain('31 anni · Bologna, IT · Donna');
    expect(text).toContain('Amo i rossi.');
    expect(text).toContain('Affinità 82%');
    expect(text).toContain('Vini');
    expect(text).toContain('Birre');
    expect(text).not.toContain('Amari');
    expect(text).toContain('95/100');
  });

  it('hides the affinity when not given and says when the card is empty', () => {
    const fixture = TestBed.createComponent(ProfileCard);
    fixture.componentRef.setInput('profile', testProfile('u1'));
    fixture.componentRef.setInput('top', []);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).not.toContain('Affinità');
    expect(text).toContain('Scheda gusti ancora vuota.');
  });
});
