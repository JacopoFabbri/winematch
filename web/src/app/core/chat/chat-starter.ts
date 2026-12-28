import { Injectable, inject } from '@angular/core';
import { Router } from '@angular/router';
import { ChatApi } from '../api/chat.api';

/** "Scrivi" on a card or a profile: opens the existing chat with that person, or a new temporary one. */
@Injectable({ providedIn: 'root' })
export class ChatStarter {
  private readonly api = inject(ChatApi);
  private readonly router = inject(Router);

  async open(userId: string): Promise<void> {
    const detail = await this.api.start(userId);
    await this.router.navigate(['/chats', detail.chat.id]);
  }
}
