import { TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { EventsApi } from '../../core/api/events.api';
import { EventAnswer, EventChat, Guest, WineEvent } from '../../core/api/events.models';
import { CommentPage } from '../../core/api/social.models';
import { testEvent } from '../../core/test-data';
import { EventDetail } from './event';

class FakeEventsApi {
  event: WineEvent = testEvent('e1', { canSeeGuests: true, isOrganizer: true });
  readonly calls: string[] = [];
  chatNow: EventChat = { status: 'Off', chatId: null };

  chat(): Promise<EventChat> {
    return Promise.resolve(this.chatNow);
  }

  openChat(): Promise<EventChat> {
    return Promise.resolve({ status: 'Open', chatId: 'c9' });
  }

  get(): Promise<WineEvent> {
    return Promise.resolve(this.event);
  }

  guests(): Promise<{ items: readonly Guest[] }> {
    return Promise.resolve({ items: [{ user: { userId: 'b', displayName: 'Bruno', avatarUrl: null }, answer: 'Maybe', invitedBy: null }] });
  }

  comments(): Promise<CommentPage> {
    return Promise.resolve({ items: [], page: 1, pageSize: 20, total: 0 });
  }

  answer(_id: string, answer: EventAnswer): Promise<WineEvent> {
    this.calls.push(`answer:${answer}`);
    this.event = { ...this.event, viewerAnswer: answer, counts: { ...this.event.counts, going: 1 } };
    return Promise.resolve(this.event);
  }

  clearAnswer(): Promise<WineEvent> {
    this.calls.push('clear');
    this.event = { ...this.event, viewerAnswer: null, counts: { ...this.event.counts, going: 0 } };
    return Promise.resolve(this.event);
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

function button(element: HTMLElement, text: string): HTMLButtonElement | undefined {
  return [...element.querySelectorAll('button')].find((b) => b.textContent?.trim().startsWith(text));
}

describe('EventDetail', () => {
  it('shows the guests to who may see them, answers, and the same answer again takes it back', async () => {
    const api = new FakeEventsApi();
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: EventsApi, useValue: api }] });
    const fixture = TestBed.createComponent(EventDetail);
    fixture.componentRef.setInput('eventId', 'e1');
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Event e1');
    expect(element.textContent).toContain('Bruno');
    expect(element.textContent).toContain('Modifica');

    button(element, 'Partecipo')?.click();
    await settle();
    fixture.detectChanges();
    expect(button(element, 'Partecipo')?.getAttribute('aria-pressed')).toBe('true');
    expect(button(element, 'Partecipo')?.textContent).toContain('(1)');

    button(element, 'Partecipo')?.click();
    await settle();
    fixture.detectChanges();
    expect(api.calls).toEqual(['answer:Going', 'clear']);
    expect(button(element, 'Partecipo')?.getAttribute('aria-pressed')).toBe('false');
  });

  it('hides the answer buttons when the organizer did not turn them on', async () => {
    const api = new FakeEventsApi();
    api.event = testEvent('e2', { options: { answers: false, guestListVisible: false, guestsCanInvite: false, groupChat: false } });
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: EventsApi, useValue: api }] });
    const fixture = TestBed.createComponent(EventDetail);
    fixture.componentRef.setInput('eventId', 'e2');
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(button(element, 'Partecipo')).toBeUndefined();
    expect(element.textContent).not.toContain('Invitati');
    expect(element.textContent).not.toContain('Elimina evento');
  });

  it('the organizer opens the group chat; who does not go is told how to enter', async () => {
    const options = { answers: true, guestListVisible: false, guestsCanInvite: false, groupChat: true };
    for (const isOrganizer of [true, false]) {
      TestBed.resetTestingModule();
      const api = new FakeEventsApi();
      api.event = testEvent('e3', { options, isOrganizer });
      api.chatNow = { status: isOrganizer ? 'NotOpen' : 'NotGoing', chatId: null };
      TestBed.configureTestingModule({ providers: [provideRouter([{ path: '**', children: [] }]), { provide: EventsApi, useValue: api }] });
      const fixture = TestBed.createComponent(EventDetail);
      fixture.componentRef.setInput('eventId', 'e3');
      fixture.detectChanges();
      await settle();
      fixture.detectChanges();
      const element = fixture.nativeElement as HTMLElement;

      if (isOrganizer) {
        button(element, 'Apri la chat del gruppo')!.click();
        await settle();
        expect(TestBed.inject(Router).url).toBe('/chats/c9');
      } else {
        expect(button(element, 'Apri la chat del gruppo')).toBeUndefined();
        expect(element.textContent).toContain('rispondi «Partecipo» per entrarci');
        api.chatNow = { status: 'Open', chatId: 'c9' };
        button(element, 'Partecipo')!.click();
        await settle();
        fixture.detectChanges();
        expect(element.querySelector('a[href="/chats/c9"]')?.textContent).toContain('Chat del gruppo');
      }
    }
  });
});
