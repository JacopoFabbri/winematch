import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { ChatApi } from '../../core/api/chat.api';
import { ChatPreferences } from '../../core/api/chat.models';
import { AuthService } from '../../core/auth/auth.service';
import { ChatEngine } from '../../core/chat/chat-engine';
import { LiveEvents } from '../../core/live/live-events';
import { Chats } from './chats';

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

interface ChatsInternals {
  preferences(): ChatPreferences | null;
  error(): string | null;
  setPreference(change: Partial<ChatPreferences>): Promise<void>;
}

describe('Chats', () => {
  it('shows and saves read receipts and "is typing", and puts a refused change back', async () => {
    const saved: ChatPreferences[] = [];
    let refuse = false;
    const api = {
      list: () => Promise.resolve({ items: [], page: 1, pageSize: 20, total: 0 }),
      devices: () => Promise.resolve([]),
      preferences: () => Promise.resolve({ readReceipts: true, typingIndicators: true }),
      savePreferences: (p: ChatPreferences) => {
        saved.push(p);
        return refuse ? Promise.reject(new Error('down')) : Promise.resolve(p);
      },
    };
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: ChatApi, useValue: api },
        { provide: ChatEngine, useValue: { deviceId: () => Promise.resolve('d1') } },
        { provide: AuthService, useValue: { user: signal({ userId: 'me' }) } },
        { provide: LiveEvents, useValue: { events: new Subject() } },
      ],
    });
    const fixture = TestBed.createComponent(Chats);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const page = fixture.componentInstance as unknown as ChatsInternals;

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Conferme di lettura');
    await page.setPreference({ readReceipts: false });
    expect(saved).toEqual([{ readReceipts: false, typingIndicators: true }]);
    expect(page.preferences()).toEqual({ readReceipts: false, typingIndicators: true });

    refuse = true;
    await page.setPreference({ typingIndicators: false });
    expect(page.preferences()).toEqual({ readReceipts: false, typingIndicators: true });
    expect(page.error()).not.toBeNull();
  });
});
