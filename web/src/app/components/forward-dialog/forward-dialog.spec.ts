import { TestBed } from '@angular/core/testing';
import { EventsApi } from '../../core/api/events.api';
import { SocialApi } from '../../core/api/social.api';
import { ForwardDialog } from './forward-dialog';

const social = {
  searched: [] as string[],
  list: () => Promise.resolve({ items: [{ userId: 'f', displayName: 'Franca', since: '' }], page: 1, pageSize: 20, total: 1 }),
  search(name: string) {
    this.searched.push(name);
    return Promise.resolve([{ userId: 'z', displayName: 'Zoe', cityName: 'Milano' }]);
  },
};

const events = {
  invited: [] as string[],
  invite(eventId: string, userId: string, source: string) {
    this.invited.push(`${eventId}/${userId}/${source}`);
    return Promise.resolve({ created: true, chatId: null });
  },
};

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('ForwardDialog', () => {
  it('starts from the followed people, finds others by name and invites them', async () => {
    TestBed.configureTestingModule({ providers: [{ provide: SocialApi, useValue: social }, { provide: EventsApi, useValue: events }] });
    const fixture = TestBed.createComponent(ForwardDialog);
    fixture.componentRef.setInput('eventId', 'e1');
    fixture.componentRef.setInput('open', true);
    const update = async () => {
      fixture.detectChanges();
      await settle();
      fixture.detectChanges();
    };
    // The dialog may live in an overlay outside the component.
    const text = () => document.body.textContent ?? '';
    const submit = async (value: string) => {
      const input = document.querySelector<HTMLInputElement>('ui-search-field input')!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
      fixture.detectChanges();
      input.closest('form')!.dispatchEvent(new Event('submit', { cancelable: true }));
      await update();
    };
    document.body.appendChild(fixture.nativeElement);
    await update();
    expect(text()).toContain('Franca');

    await submit('z');
    expect(social.searched).toEqual([]);
    expect(text()).toContain('Scrivi almeno due lettere del nome.');

    await submit(' zoe ');
    expect(social.searched).toEqual(['zoe']);
    expect(text()).toContain('Milano');
    expect(text()).not.toContain('Franca');
    [...document.querySelectorAll('button')].find((b) => b.textContent?.trim() === 'Invita')!.click();
    await update();
    expect(events.invited).toEqual(['e1/z/Forward']);
    expect(text()).toContain('Invitato');

    await submit('');
    expect(text()).toContain('Franca');
  });
});
