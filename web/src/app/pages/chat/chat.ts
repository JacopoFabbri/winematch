import { Component, DestroyRef, OnDestroy, OnInit, computed, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiChip, UiEmptyState, UiIcon, UiInput, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { filter } from 'rxjs';
import { EventCard } from '../../components/event-card/event-card';
import { ReportDialog } from '../../components/report-dialog/report-dialog';
import { SafetyCodeDialog } from '../../components/safety-code-dialog/safety-code-dialog';
import { ModerationApi } from '../../core/api/moderation.api';
import { ReportSubject } from '../../core/api/moderation.models';
import { ChatApi } from '../../core/api/chat.api';
import { EventsApi } from '../../core/api/events.api';
import { WineEvent } from '../../core/api/events.models';
import { ChatDetail, Chat as ChatModel } from '../../core/api/chat.models';
import { AuthService } from '../../core/auth/auth.service';
import { ChatPhoto, MAX_TEXT_LENGTH } from '../../core/chat/chat-content';
import { ChatEngine, ChatReadiness, ChatSafety, ChatWaitingError } from '../../core/chat/chat-engine';
import { decryptPhoto, encryptPhoto } from '../../core/chat/chat-media';
import { StoredMessage } from '../../core/chat/chat-store';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { LiveEvent, LiveEvents } from '../../core/live/live-events';
import { UnreadCounts } from '../../core/live/unread-counts';

/** Typing events at most this often; the other side shows "sta scrivendo…" for TYPING_SHOWN_MS after each. */
const TYPING_SEND_MS = 3000;
const TYPING_SHOWN_MS = 6000;

/**
 * When the people of an event chat change, every open page could add or remove them: each waits a random time up to
 * this, so the first one does it and the others only follow.
 */
const GROUP_SYNC_SPREAD_MS = 3000;

/** The last messages sent with a report of the chat, within the size the server keeps. */
const EVIDENCE_MESSAGES = 30;
const MAX_EVIDENCE = 20000;

/**
 * One chat. Messages are decrypted in this browser (MLS); the server sees only ciphertext. Read receipts and
 * "sta scrivendo…" are not encrypted: the server needs them to notify the other side, and the user can turn them off.
 */
@Component({
  selector: 'app-chat',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiChip, UiIcon, UiInput, UiAlert, UiEmptyState, UiSkeleton, EventCard, ReportDialog, SafetyCodeDialog],
  templateUrl: './chat.html',
  styleUrl: './chat.scss',
})
export class Chat implements OnInit, OnDestroy {
  private readonly api = inject(ChatApi);
  private readonly eventsApi = inject(EventsApi);
  private readonly engine = inject(ChatEngine);
  private readonly counts = inject(UnreadCounts);
  private readonly times = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'short', timeStyle: 'short' });
  private readonly days = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium' });
  private readonly loadingPhotos = new Set<string>();
  private typingTimer: ReturnType<typeof setTimeout> | null = null;
  private groupTimer: ReturnType<typeof setTimeout> | null = null;
  private lastTypingSent = 0;

  readonly chatId = input.required<string>();

  protected readonly me = inject(AuthService).user().userId;
  protected readonly maxLength = MAX_TEXT_LENGTH;
  protected readonly chat = signal<ChatModel | null>(null);
  protected readonly events = signal<readonly WineEvent[]>([]);
  protected readonly messages = signal<readonly StoredMessage[]>([]);
  protected readonly readiness = signal<ChatReadiness | null>(null);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly sending = signal(false);
  protected readonly draft = signal('');
  /** Who is typing; null: nobody. */
  protected readonly typing = signal<string | null>(null);
  protected readonly photos = signal<ReadonlyMap<string, string>>(new Map());
  protected readonly notice = signal<string | null>(null);
  protected readonly safety = signal<ChatSafety | null>(null);
  protected readonly safetyOpen = signal(false);
  /** Until the preference is known, nothing about typing leaves this browser. */
  private sendsTyping = false;
  protected readonly reportOpen = signal(false);
  protected readonly reportSubject = signal<ReportSubject | null>(null);
  private readonly moderation = inject(ModerationApi);
  private readonly router = inject(Router);

  /** The chat of an event: more people, no safety code, no "Letto". */
  protected readonly isGroup = computed(() => !!this.chat()?.eventId);
  /** Only in a chat of two. */
  protected readonly other = computed(() => (this.isGroup() ? null : (this.chat()?.participants.find((p) => p.userId !== this.me) ?? null)));
  protected readonly title = computed(() => this.titleOf(this.chat()));
  /** Without the messages of who blocked, or was blocked by, the user. */
  protected readonly visible = computed(() => {
    const hidden = new Set(this.chat()?.participants.filter((x) => x.hidden).map((x) => x.userId));
    return hidden.size ? this.messages().filter((m) => !hidden.has(m.senderUserId)) : this.messages();
  });
  protected readonly subtitle = computed(() => this.subtitleOf(this.chat()));
  /** The newest own message the other person has read: "Letto" goes under it. */
  protected readonly lastReadOwnSeq = computed(() => this.lastReadOwn());
  protected readonly typingLabel = computed(() => $localize`:@@chat.typing:${this.nameOf(this.typing())}:name: sta scrivendo…`);

  constructor() {
    const destroyed = inject(DestroyRef);
    this.engine.changed
      .pipe(
        filter((chatId) => chatId === this.chatId()),
        takeUntilDestroyed(destroyed),
      )
      .subscribe(() => void this.reloadMessages());
    inject(LiveEvents)
      .events.pipe(
        filter((event) => event.chatId === this.chatId()),
        takeUntilDestroyed(destroyed),
      )
      .subscribe((event) => void this.onLive(event));
  }

  async ngOnInit(): Promise<void> {
    void this.loadPreferences();
    try {
      await this.applyDetail(await this.api.get(this.chatId()));
      await this.sync();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  ngOnDestroy(): void {
    if (this.typingTimer) {
      clearTimeout(this.typingTimer);
    }
    if (this.groupTimer) {
      clearTimeout(this.groupTimer);
    }

    for (const url of this.photos().values()) {
      URL.revokeObjectURL(url);
    }
  }

  protected textOf(message: StoredMessage): string | null {
    return message.content?.t === 'text' ? message.content.body : null;
  }

  protected photoOf(message: StoredMessage): ChatPhoto | null {
    return message.content?.t === 'photo' ? message.content : null;
  }

  /** The name of a participant; who left the chat of an event is no longer known by name. */
  protected nameOf(userId: string | null): string {
    const person = this.chat()?.participants.find((x) => x.userId === userId);
    if (person) {
      return person.displayName ?? $localize`:@@chat.deletedProfile:Profilo eliminato`;
    }
    return $localize`:@@chat.formerMember:Non è più nella chat`;
  }

  protected isMember(userId: string): boolean {
    return this.chat()?.participants.some((x) => x.userId === userId && x.displayName !== null) ?? false;
  }

  protected timeOf(message: StoredMessage): string {
    return this.times.format(new Date(message.sentAt));
  }

  protected onDraft(event: Event): void {
    this.draft.set((event.target as HTMLTextAreaElement).value);
    const now = Date.now();
    if (this.sendsTyping && now - this.lastTypingSent > TYPING_SEND_MS) {
      this.lastTypingSent = now;
      this.api.typing(this.chatId()).catch(() => undefined);
    }
  }

  /** Enter sends, Shift+Enter starts a new line. */
  protected onEnter(event: Event): void {
    if ((event as KeyboardEvent).shiftKey) {
      return;
    }

    event.preventDefault();
    void this.sendText();
  }

  protected async sendText(): Promise<void> {
    const body = this.draft().trim();
    if (!body || this.sending()) {
      return;
    }

    await this.sendWith(async () => {
      await this.engine.send(this.chatId(), { t: 'text', body });
      this.draft.set('');
    });
  }

  protected async onPhotoPicked(event: Event): Promise<void> {
    const picker = event.target as HTMLInputElement;
    const file = picker.files?.[0];
    picker.value = '';
    if (!file || this.sending()) {
      return;
    }

    await this.sendWith(async () => {
      const encrypted = await encryptPhoto(file);
      const uploaded = await this.api.uploadFile(this.chatId(), encrypted.bytes);
      await this.engine.send(this.chatId(), { t: 'photo', fileId: uploaded.fileId, ...encrypted.meta });
    });
  }

  private async sendWith(work: () => Promise<void>): Promise<void> {
    this.sending.set(true);
    this.error.set(null);
    try {
      await work();
      this.readiness.set('ready');
      await this.checkSafety();
    } catch (error) {
      if (error instanceof ChatWaitingError) {
        this.readiness.set('waiting');
      } else {
        this.error.set(errorMessageOf(error));
      }
    } finally {
      this.sending.set(false);
    }
  }

  private async onLive(event: LiveEvent): Promise<void> {
    if (event.type === 'typing' && event.userId && event.userId !== this.me) {
      if (!this.chat()?.participants.some((x) => x.userId === event.userId && x.hidden)) {
        this.showTyping(event.userId);
      }
      return;
    }

    if (event.type === 'message') {
      if (event.userId !== this.me) {
        this.typing.set(null);
      }

      await this.sync().catch(() => undefined);
      return;
    }

    if (event.type === 'read' || event.type === 'chat') {
      // Read receipts and the switch to a permanent chat are in the chat itself.
      try {
        await this.applyDetail(await this.api.get(this.chatId()));
      } catch (error) {
        // Out of the chat of the event (the answer changed, the option was turned off), or a chat deleted meanwhile.
        this.error.set(errorMessageOf(error));
        return;
      }
      if (event.type === 'chat' && this.isGroup()) {
        this.syncGroupSoon();
      }
    }
  }

  private syncGroupSoon(): void {
    if (this.groupTimer) {
      clearTimeout(this.groupTimer);
    }

    this.groupTimer = setTimeout(() => void this.sync().catch(() => undefined), Math.random() * GROUP_SYNC_SPREAD_MS);
  }

  private titleOf(chat: ChatModel | null): string {
    if (chat?.eventId) {
      return chat.title ?? $localize`:@@chat.eventChat:Chat dell'evento`;
    }

    return this.other()?.displayName ?? $localize`:@@chat.deletedProfile:Profilo eliminato`;
  }

  /** The chat, and the events sent in it (one that was deleted, or is no longer visible, is left out). */
  private async applyDetail(detail: ChatDetail): Promise<void> {
    this.chat.set(detail.chat);
    const ids = (detail.events ?? []).map((e) => e.eventId);
    if (ids.join() === this.events().map((e) => e.id).join()) {
      return;
    }
    const loaded = await Promise.all(ids.map((id) => this.eventsApi.get(id).catch(() => null)));
    this.events.set(loaded.filter((e): e is WineEvent => e !== null));
  }

  private async loadPreferences(): Promise<void> {
    const preferences = await this.api.preferences().catch(() => null);
    this.sendsTyping = preferences?.typingIndicators === true;
  }

  /** The user knows the code on the screen (seen, or compared with the other person). */
  protected async acknowledgeSafety(verified: boolean): Promise<void> {
    const shown = this.safety();
    if (!shown) {
      return;
    }
    try {
      await this.engine.acknowledgeSafety(this.chatId(), shown.code, verified);
      await this.checkSafety();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  private async checkSafety(): Promise<void> {
    if (this.isGroup()) {
      // It changes with every person who enters or leaves: a warning each time would teach to ignore it.
      return;
    }
    // Not being able to compute it must not stop the chat; the last known one stays on the screen.
    this.safety.set(await this.engine.safety(this.chatId()).catch(() => this.safety()));
  }

  private async sync(): Promise<void> {
    this.readiness.set(await this.engine.sync(this.chatId()));
    await this.checkSafety();
    await this.reloadMessages();
    await this.markRead();
  }

  private async reloadMessages(): Promise<void> {
    const messages = await this.engine.messages(this.chatId());
    this.messages.set(messages);
    for (const message of messages) {
      const photo = this.photoOf(message);
      if (photo) {
        void this.loadPhoto(photo);
      }
    }
  }

  /** Only while the page is in front: a chat open in a background tab is not "read". */
  private async markRead(): Promise<void> {
    if (document.visibilityState !== 'visible' || !this.messages().some((m) => m.senderUserId !== this.me)) {
      return;
    }

    await this.api.markRead(this.chatId());
    void this.counts.refresh();
  }

  private async loadPhoto(photo: ChatPhoto): Promise<void> {
    if (this.photos().has(photo.fileId) || this.loadingPhotos.has(photo.fileId)) {
      return;
    }

    this.loadingPhotos.add(photo.fileId);
    try {
      const cipher = await this.api.downloadFile(this.chatId(), photo.fileId);
      const plain = await decryptPhoto(cipher, photo);
      const url = URL.createObjectURL(new Blob([plain as BlobPart], { type: photo.mime }));
      this.photos.update((map) => new Map(map).set(photo.fileId, url));
    } catch {
      // The photo stays a placeholder: removed with the chat, or not decryptable.
    } finally {
      this.loadingPhotos.delete(photo.fileId);
    }
  }

  private showTyping(userId: string): void {
    this.typing.set(userId);
    if (this.typingTimer) {
      clearTimeout(this.typingTimer);
    }

    this.typingTimer = setTimeout(() => this.typing.set(null), TYPING_SHOWN_MS);
  }

  private subtitleOf(chat: ChatModel | null): string {
    if (chat?.eventId) {
      return $localize`:@@chat.groupSubtitle:Cifrata end-to-end · nella chat: ${chat.participants.length}:count:`;
    }

    if (!chat || chat.status === 'Permanent') {
      return $localize`:@@chat.e2e:Cifrata end-to-end`;
    }

    const expires = chat.expiresAt ? this.days.format(new Date(chat.expiresAt)) : '';
    return chat.startedBy === this.me
      ? $localize`:@@chat.temporaryMine:Temporanea fino al ${expires}:date:: diventa definitiva quando ti rispondono`
      : $localize`:@@chat.temporaryTheirs:Temporanea fino al ${expires}:date:: rispondi per renderla definitiva`;
  }

  private lastReadOwn(): number | null {
    const readAt = this.other()?.lastReadAt;
    if (!readAt) {
      return null;
    }

    const limit = Date.parse(readAt);
    let seq: number | null = null;
    for (const message of this.messages()) {
      if (message.senderUserId === this.me && Date.parse(message.sentAt) <= limit) {
        seq = message.seq;
      }
    }

    return seq;
  }

  /**
   * The server cannot read the chat (end-to-end encrypted): the report carries the last messages as this browser
   * decrypted them, so the moderators can judge.
   */
  protected reportChat(): void {
    if (!this.other()) {
      return;
    }
    this.reportSubject.set({ targetType: 'Chat', targetId: this.chatId(), evidence: this.evidence() });
    this.reportOpen.set(true);
  }

  /** In the chat of an event the person reported is the one who wrote the message. */
  protected reportMember(userId: string): void {
    this.reportSubject.set({ targetType: 'Chat', targetId: this.chatId(), parentId: userId, evidence: this.evidence() });
    this.reportOpen.set(true);
  }

  protected onReported(): void {
    this.notice.set($localize`:@@report.sent:Segnalazione inviata: la vedranno i moderatori.`);
  }

  protected async block(): Promise<void> {
    const other = this.other();
    const question = $localize`:@@chat.blockConfirm:Bloccare ${this.title()}:name:? La chat sparisce per entrambi e non potrete più scrivervi.`;
    if (!other || !confirm(question)) {
      return;
    }
    try {
      await this.moderation.block(other.userId);
      await this.router.navigate(['/chats']);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  private evidence(): string {
    const lines: string[] = [];
    for (const message of this.messages().slice(-EVIDENCE_MESSAGES)) {
      const who = message.senderUserId === this.me ? 'me' : message.senderUserId;
      const content = message.content;
      const text = content?.t === 'text' ? content.body : content?.t === 'photo' ? '[photo]' : '[unreadable]';
      lines.push(`[${message.sentAt}] ${who}: ${text}`);
    }
    return lines.join('\n').slice(-MAX_EVIDENCE);
  }
}
