import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { EventsApi } from '../../core/api/events.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { SocialApi } from '../../core/api/social.api';
import { EventEdit } from './event-edit';

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

function setup(found: boolean) {
  const api = {
    import: (url: string) => Promise.resolve({ found, title: found ? 'Festa del vino' : null, description: null, imageDataUrl: null, sourceUrl: url }),
  };
  TestBed.configureTestingModule({
    providers: [provideRouter([]), { provide: EventsApi, useValue: api }, { provide: ProfilesApi, useValue: { get: () => Promise.resolve({ city: { osmId: 'R1', name: 'Milano', countryCode: 'IT' } }) } }, { provide: SocialApi, useValue: {} }],
  });
  const fixture = TestBed.createComponent(EventEdit);
  fixture.detectChanges();
  return { fixture, element: fixture.nativeElement as HTMLElement };
}

async function importLink(fixture: ReturnType<typeof setup>['fixture'], element: HTMLElement): Promise<void> {
  // The form registers its fields after the first render.
  await settle();
  fixture.detectChanges();
  const input = element.querySelector<HTMLInputElement>('input[name="importUrl"]')!;
  input.value = 'https://www.instagram.com/p/abc/';
  input.dispatchEvent(new Event('input'));
  fixture.detectChanges();
  input.closest('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
  await settle();
  fixture.detectChanges();
}

describe('EventEdit', () => {
  it('a link with nothing to read says why and what to do', async () => {
    const { fixture, element } = setup(false);

    await importLink(fixture, element);

    const notice = element.querySelector('ui-alert')!;
    expect(notice.textContent).toContain('non abbiamo trovato nulla da importare');
    expect(notice.textContent).toContain('Scrivi tu titolo e descrizione');
  });

  it('a readable link fills the title', async () => {
    const { fixture, element } = setup(true);

    await importLink(fixture, element);
    await settle();
    fixture.detectChanges();

    expect(element.textContent).toContain('Dati letti dal link');
    expect([...element.querySelectorAll('input')].some((i) => i.value === 'Festa del vino')).toBe(true);
  });

  it('the group chat needs the answers of the guests', () => {
    const { fixture, element } = setup(false);
    const toggle = (text: string) => [...element.querySelectorAll('ui-switch')].find((s) => s.textContent?.includes(text))!.querySelector('input')!;

    const answers = toggle('Risposte degli invitati');
    if (!answers.checked) {
      answers.click();
      fixture.detectChanges();
    }
    toggle('Chat di gruppo').click();
    fixture.detectChanges();
    expect(toggle('Chat di gruppo').checked).toBe(true);

    answers.click();
    fixture.detectChanges();
    expect(toggle('Chat di gruppo').checked).toBe(false);
    expect(toggle('Chat di gruppo').disabled).toBe(true);
  });
});
