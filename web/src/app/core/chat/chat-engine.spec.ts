import { HttpErrorResponse } from '@angular/common/http';
import { Injector, signal } from '@angular/core';
import { ChatApi } from '../api/chat.api';
import {
  Chat,
  ChatDetail,
  ChatDevice,
  ChatMessage,
  ChatMessageList,
  ChatWelcome,
  ClaimedKeyPackage,
  KeyPackageCount,
  KeyPackageUpload,
  SendChatMessageRequest,
  SentChatMessage,
} from '../api/chat.models';
import { AuthService } from '../auth/auth.service';
import { ChatEngine } from './chat-engine';
import { CHAT_LOCK, CHAT_STORE_FACTORY, ChatLock, ChatStore, StoredDevice, StoredGroup, StoredKeyPackage, StoredMessage, StoredSafety } from './chat-store';

/** The Chat service in memory: epochs, per-device welcomes, single-use key packages. */
class FakeServer {
  private nextSeq = 1;
  private readonly stale = new Map<string, readonly string[]>();
  readonly devices: ChatDevice[] = [];
  readonly packages = new Map<string, { userId: string; upload: KeyPackageUpload }[]>();
  readonly welcomes = new Map<string, ChatWelcome[]>();
  readonly chats = new Map<string, { chat: Chat; messages: ChatMessage[] }>();

  apiFor(userId: string): ChatApi {
    const server = this;
    const api: Partial<ChatApi> = {
      registerDevice: async (key) => {
        const device: ChatDevice = { deviceId: crypto.randomUUID(), userId, signaturePublicKey: key, createdAt: '', lastSeenAt: '' };
        server.devices.push(device);
        return device;
      },
      devices: async () => server.devices.filter((d) => d.userId === userId),
      countKeyPackages: async (deviceId) => server.count(deviceId),
      uploadKeyPackages: async (deviceId, uploads) => {
        const list = server.packages.get(deviceId) ?? [];
        list.push(...uploads.map((upload) => ({ userId, upload })));
        server.packages.set(deviceId, list);
        return server.count(deviceId);
      },
      welcomes: async (deviceId) => [...(server.welcomes.get(deviceId) ?? [])],
      acknowledgeWelcome: async (deviceId, welcomeId) => {
        server.welcomes.set(deviceId, (server.welcomes.get(deviceId) ?? []).filter((w) => w.id !== welcomeId));
      },
      get: async (chatId) => server.detail(userId, chatId),
      claimKeyPackages: async (chatId, deviceIds) => server.claim(chatId, deviceIds),
      send: async (chatId, request) => server.send(userId, chatId, request),
      messages: async (chatId, afterSeq, limit) => server.list(userId, chatId, afterSeq, limit),
    };
    return api as ChatApi;
  }

  /** What the gateway does when somebody answers the event: these are the people now. */
  setPeople(chatId: string, users: readonly string[]): void {
    const entry = this.chats.get(chatId)!;
    entry.chat = { ...entry.chat, participants: users.map((userId) => ({ userId, displayName: userId, lastReadAt: null })) };
  }

  /** The next read of the chat by that user has these people: an answer on its way while they changed. */
  staleOnce(chatId: string, userId: string, users: readonly string[]): void {
    this.stale.set(`${chatId}/${userId}`, users);
  }

  startForEvent(organizer: string, others: readonly string[]): string {
    const id = this.start(organizer, organizer);
    this.chats.get(id)!.chat = { ...this.chats.get(id)!.chat, status: 'Permanent', eventId: 'e1', title: 'Festa' };
    this.setPeople(id, [organizer, ...others]);
    return id;
  }

  start(from: string, to: string): string {
    const id = crypto.randomUUID();
    const chat: Chat = {
      id,
      status: 'Temporary',
      startedBy: from,
      participants: [from, to].map((userId) => ({ userId, displayName: userId, lastReadAt: null })),
      createdAt: '',
      expiresAt: null,
      lastMessageAt: null,
      epoch: 0,
      unread: 0,
    };
    this.chats.set(id, { chat, messages: [] });
    return id;
  }

  removeDevice(deviceId: string): void {
    this.devices.splice(this.devices.findIndex((d) => d.deviceId === deviceId), 1);
  }

  private count(deviceId: string): KeyPackageCount {
    const list = this.packages.get(deviceId) ?? [];
    return { available: list.filter((p) => !p.upload.isLastResort).length, hasLastResort: list.some((p) => p.upload.isLastResort) };
  }

  private detail(userId: string, chatId: string): ChatDetail {
    const entry = this.require(userId, chatId);
    const stale = this.stale.get(`${chatId}/${userId}`);
    this.stale.delete(`${chatId}/${userId}`);
    const users = stale ?? entry.chat.participants.map((p) => p.userId);
    return { chat: entry.chat, devices: this.devices.filter((d) => users.includes(d.userId)) };
  }

  private claim(chatId: string, deviceIds: readonly string[]): ClaimedKeyPackage[] {
    const claimed: ClaimedKeyPackage[] = [];
    for (const deviceId of deviceIds) {
      const list = this.packages.get(deviceId) ?? [];
      const index = list.findIndex((p) => !p.upload.isLastResort);
      const chosen = index >= 0 ? list.splice(index, 1)[0] : list.find((p) => p.upload.isLastResort);
      if (chosen) {
        claimed.push({ deviceId, userId: chosen.userId, keyPackageId: chosen.upload.id, data: chosen.upload.data });
      }
    }

    return claimed;
  }

  private send(userId: string, chatId: string, request: SendChatMessageRequest): SentChatMessage {
    const entry = this.require(userId, chatId);
    if (request.epoch !== entry.chat.epoch) {
      throw new HttpErrorResponse({ status: 409, error: { code: 'CHAT_EPOCH_CONFLICT' } });
    }

    const seq = this.nextSeq++;
    entry.messages.push({ seq, kind: request.kind, senderUserId: userId, senderDeviceId: request.deviceId, epoch: request.epoch, data: request.data, sentAt: `t${seq}` });
    if (request.kind === 'Commit') {
      entry.chat = { ...entry.chat, epoch: entry.chat.epoch + 1 };
      for (const welcome of request.welcomes ?? []) {
        const list = this.welcomes.get(welcome.deviceId) ?? [];
        list.push({ id: crypto.randomUUID(), chatId, keyPackageId: welcome.keyPackageId, commitSeq: seq, commitEpoch: request.epoch, data: welcome.data });
        this.welcomes.set(welcome.deviceId, list);
      }
    }

    return { seq, sentAt: `t${seq}`, chat: entry.chat };
  }

  private list(userId: string, chatId: string, afterSeq: number, limit: number): ChatMessageList {
    const after = this.require(userId, chatId).messages.filter((m) => m.seq > afterSeq);
    return { items: after.slice(0, limit), hasMore: after.length > limit };
  }

  private require(userId: string, chatId: string) {
    const entry = this.chats.get(chatId);
    if (!entry || !entry.chat.participants.some((p) => p.userId === userId)) {
      throw new HttpErrorResponse({ status: 404, error: { code: 'CONVERSATION_NOT_FOUND' } });
    }

    return entry;
  }
}

class MemoryStore implements ChatStore {
  private dev: StoredDevice | undefined;
  private readonly packages = new Map<string, StoredKeyPackage>();
  private readonly groups = new Map<string, StoredGroup>();
  private readonly items = new Map<string, StoredMessage>();
  private readonly codes = new Map<string, StoredSafety>();

  async device() {
    return this.dev;
  }
  async saveDevice(device: StoredDevice) {
    this.dev = device;
  }
  async keyPackage(id: string) {
    return this.packages.get(id);
  }
  async saveKeyPackages(packages: readonly StoredKeyPackage[]) {
    packages.forEach((p) => this.packages.set(p.id, p));
  }
  async deleteKeyPackage(id: string) {
    this.packages.delete(id);
  }
  async group(chatId: string) {
    return this.groups.get(chatId);
  }
  async saveGroup(group: StoredGroup, messages: readonly StoredMessage[]) {
    this.groups.set(group.chatId, group);
    messages.forEach((m) => this.items.set(`${m.chatId}/${m.seq}`, m));
  }
  async deleteGroup(chatId: string) {
    this.groups.delete(chatId);
  }
  async messages(chatId: string) {
    return [...this.items.values()].filter((m) => m.chatId === chatId).sort((a, b) => a.seq - b.seq);
  }
  async saveMessage(message: StoredMessage) {
    this.items.set(`${message.chatId}/${message.seq}`, message);
  }
  async safety(chatId: string) {
    return this.codes.get(chatId);
  }
  async saveSafety(chatId: string, safety: StoredSafety) {
    this.codes.set(chatId, safety);
  }
  async clear() {
    this.codes.clear();
    this.dev = undefined;
    this.packages.clear();
    this.groups.clear();
    this.items.clear();
  }
}

const chain: ChatLock = (_name, task) => task();

/** One browser of a user: its own store (device keys), the same server. */
function browser(server: FakeServer, userId: string): ChatEngine {
  const store = new MemoryStore();
  return Injector.create({
    providers: [
      { provide: ChatEngine },
      { provide: ChatApi, useValue: server.apiFor(userId) },
      { provide: AuthService, useValue: { user: signal({ userId }) } },
      { provide: CHAT_STORE_FACTORY, useValue: async () => store },
      { provide: CHAT_LOCK, useValue: chain },
    ],
  }).get(ChatEngine);
}

function texts(messages: readonly StoredMessage[]): (string | null)[] {
  return messages.map((m) => (m.content?.t === 'text' ? m.content.body : null));
}

describe('ChatEngine (MLS end to end)', () => {
  it('first message creates the group, the recipient joins from the welcome and both read each other', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');

    await anna.send(chat, { t: 'text', body: 'ciao Bruno' });
    expect(await bruno.sync(chat)).toBe('ready');
    await bruno.send(chat, { t: 'text', body: 'ciao Anna' });
    await anna.sync(chat);

    expect(texts(await bruno.messages(chat))).toEqual(['ciao Bruno', 'ciao Anna']);
    expect(texts(await anna.messages(chat))).toEqual(['ciao Bruno', 'ciao Anna']);
    // The server only ever saw ciphertext.
    const stored = server.chats.get(chat)!.messages.map((m) => atob(m.data)).join();
    expect(stored).not.toContain('ciao');
  }, 30000);

  it('a new device is added by the next member that syncs and reads only what follows', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');
    await anna.send(chat, { t: 'text', body: 'prima' });

    const brunoPhone = browser(server, 'bruno');
    await brunoPhone.ready();
    expect(await brunoPhone.sync(chat)).toBe('waiting');

    await anna.sync(chat);
    await anna.send(chat, { t: 'text', body: 'dopo' });
    expect(await brunoPhone.sync(chat)).toBe('ready');
    await bruno.sync(chat);

    expect(texts(await brunoPhone.messages(chat))).toEqual(['dopo']);
    expect(texts(await bruno.messages(chat))).toEqual(['prima', 'dopo']);
  }, 30000);

  it('a device without the group makes it again when it writes, and every device follows', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');
    await anna.send(chat, { t: 'text', body: 'prima' });
    await bruno.sync(chat);

    const brunoPhone = browser(server, 'bruno');
    await brunoPhone.ready();
    await brunoPhone.send(chat, { t: 'text', body: 'dal telefono' });
    // Anna's group is behind: her message is refused once, she moves to the new group and sends again.
    await anna.send(chat, { t: 'text', body: 'ricevuto' });
    await bruno.sync(chat);
    await brunoPhone.sync(chat);

    expect(texts(await anna.messages(chat))).toEqual(['prima', 'dal telefono', 'ricevuto']);
    expect(texts(await bruno.messages(chat))).toEqual(['prima', 'dal telefono', 'ricevuto']);
    expect(texts(await brunoPhone.messages(chat))).toEqual(['dal telefono', 'ricevuto']);
  }, 30000);

  it('a chat whose devices are all gone works again from new browsers', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');
    await anna.send(chat, { t: 'text', body: 'vecchio' });
    await bruno.sync(chat);

    // Both clear their browsers: the old devices stay on the server, nobody can use them.
    const annaNew = browser(server, 'anna');
    const brunoNew = browser(server, 'bruno');
    await annaNew.ready();
    await brunoNew.ready();
    expect(await annaNew.sync(chat)).toBe('waiting');
    await annaNew.send(chat, { t: 'text', body: 'di nuovo' });
    expect(await brunoNew.sync(chat)).toBe('ready');
    await brunoNew.send(chat, { t: 'text', body: 'eccomi' });
    await annaNew.sync(chat);

    expect(texts(await annaNew.messages(chat))).toEqual(['di nuovo', 'eccomi']);
    expect(texts(await brunoNew.messages(chat))).toEqual(['di nuovo', 'eccomi']);
  }, 30000);

  it('two first messages at once: one device creates the group, the other joins it and resends', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');

    await Promise.all([anna.send(chat, { t: 'text', body: 'da Anna' }), bruno.send(chat, { t: 'text', body: 'da Bruno' })]);
    await anna.sync(chat);
    await bruno.sync(chat);

    expect(new Set(texts(await anna.messages(chat)))).toEqual(new Set(['da Anna', 'da Bruno']));
    expect(new Set(texts(await bruno.messages(chat)))).toEqual(new Set(['da Anna', 'da Bruno']));
    expect(server.chats.get(chat)!.messages.filter((m) => m.kind === 'Commit' && m.epoch === 0)).toHaveLength(1);
  }, 30000);

  it('a device removed from the account leaves the group and cannot read what follows', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    const brunoPhone = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const phone = await brunoPhone.deviceId();
    const chat = server.start('anna', 'bruno');
    await anna.send(chat, { t: 'text', body: 'a tutti' });
    await brunoPhone.sync(chat);

    server.removeDevice(phone);
    await anna.sync(chat);
    await anna.send(chat, { t: 'text', body: 'solo Bruno' });
    await bruno.sync(chat);
    await brunoPhone.sync(chat);

    expect(texts(await bruno.messages(chat))).toEqual(['a tutti', 'solo Bruno']);
    // Taken out: what follows is not for this browser, and is not shown as unreadable either.
    expect(texts(await brunoPhone.messages(chat))).toEqual(['a tutti']);
  }, 30000);

  it('the safety code is the same on both sides, and one more device changes it until it is acknowledged', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');
    expect(await anna.safety(chat)).toBeNull();

    await anna.send(chat, { t: 'text', body: 'ciao' });
    await bruno.sync(chat);
    const first = await anna.safety(chat);
    expect(first).toEqual({ code: expect.stringMatching(/^\d{60}$/), changed: false, verified: false });
    expect((await bruno.safety(chat))!.code).toBe(first!.code);
    await anna.acknowledgeSafety(chat, first!.code, true);
    expect((await anna.safety(chat))!.verified).toBe(true);

    // What a dishonest server would do: one more device under Bruno's name.
    await browser(server, 'bruno').ready();
    await anna.sync(chat);
    await bruno.sync(chat);
    const second = await anna.safety(chat);
    expect(second!.code).not.toBe(first!.code);
    expect(second).toMatchObject({ changed: true, verified: false });
    expect(await bruno.safety(chat)).toEqual(second);

    await anna.acknowledgeSafety(chat, second!.code, false);
    expect(await anna.safety(chat)).toEqual({ code: second!.code, changed: false, verified: false });
  }, 30000);

  it('a group made again does not lose what the others had not read yet', async () => {
    const server = new FakeServer();
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await anna.ready();
    await bruno.ready();
    const chat = server.start('anna', 'bruno');
    await anna.send(chat, { t: 'text', body: 'uno' });
    await bruno.sync(chat);
    await anna.send(chat, { t: 'text', body: 'non ancora letto' });

    // Anna writes from a new browser before anybody added it: it makes the group again.
    const phone = browser(server, 'anna');
    await phone.send(chat, { t: 'text', body: 'dal telefono' });
    await bruno.sync(chat);

    expect(texts(await bruno.messages(chat))).toEqual(['uno', 'non ancora letto', 'dal telefono']);
  }, 30000);

  it('the chat of an event: who enters reads from then on, who leaves reads nothing more, and can come back', async () => {
    const server = new FakeServer();
    const host = browser(server, 'host');
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    const carla = browser(server, 'carla');
    for (const engine of [host, anna, bruno, carla]) {
      await engine.ready();
    }
    const chat = server.startForEvent('host', ['anna', 'bruno']);
    await host.send(chat, { t: 'text', body: 'benvenuti' });
    await anna.sync(chat);
    await bruno.sync(chat);

    server.setPeople(chat, ['host', 'anna', 'bruno', 'carla']);
    await anna.sync(chat);
    await anna.send(chat, { t: 'text', body: 'ciao Carla' });
    expect(await carla.sync(chat)).toBe('ready');
    expect(texts(await carla.messages(chat))).toEqual(['ciao Carla']);

    server.setPeople(chat, ['host', 'anna', 'carla']);
    await expect(bruno.sync(chat)).rejects.toThrow();
    await carla.send(chat, { t: 'text', body: 'senza Bruno' });
    await host.sync(chat);
    await anna.sync(chat);
    expect(texts(await host.messages(chat))).toEqual(['benvenuti', 'ciao Carla', 'senza Bruno']);
    expect(texts(await anna.messages(chat))).toEqual(['benvenuti', 'ciao Carla', 'senza Bruno']);

    server.setPeople(chat, ['host', 'anna', 'carla', 'bruno']);
    await host.sync(chat);
    await host.send(chat, { t: 'text', body: 'bentornato' });
    expect(await bruno.sync(chat)).toBe('ready');
    await bruno.send(chat, { t: 'text', body: 'eccomi' });
    await carla.sync(chat);
    // "senza Bruno" was sent while he was out: neither readable nor listed as unreadable.
    expect(texts(await bruno.messages(chat))).toEqual(['benvenuti', 'ciao Carla', 'bentornato', 'eccomi']);
    expect(texts(await carla.messages(chat))).toEqual(['ciao Carla', 'senza Bruno', 'bentornato', 'eccomi']);
  }, 30000);

  it('the chat of an event: a browser that joins after people left accepts the commits they made', async () => {
    const server = new FakeServer();
    const host = browser(server, 'host');
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await host.ready();
    await anna.ready();
    await bruno.ready();
    const chat = server.startForEvent('host', ['anna']);
    await host.send(chat, { t: 'text', body: 'uno' });
    await anna.sync(chat);
    // Anna adds Bruno, then leaves before the host is back.
    server.setPeople(chat, ['host', 'anna', 'bruno']);
    await anna.sync(chat);
    server.setPeople(chat, ['host', 'bruno']);
    await bruno.send(chat, { t: 'text', body: 'due' });
    await host.sync(chat);
    await host.send(chat, { t: 'text', body: 'tre' });
    await bruno.sync(chat);

    expect(texts(await host.messages(chat))).toEqual(['uno', 'due', 'tre']);
    expect(texts(await bruno.messages(chat))).toEqual(['due', 'tre']);
    expect(server.chats.get(chat)!.messages.filter((m) => m.kind === 'Commit')).toHaveLength(3);
  }, 30000);

  it('an older list of people does not undo the change another device just made', async () => {
    const server = new FakeServer();
    const host = browser(server, 'host');
    const anna = browser(server, 'anna');
    const bruno = browser(server, 'bruno');
    await host.ready();
    await anna.ready();
    await bruno.ready();
    const chat = server.startForEvent('host', ['anna']);
    await host.send(chat, { t: 'text', body: 'uno' });
    await anna.sync(chat);
    server.setPeople(chat, ['host', 'anna', 'bruno']);
    await anna.sync(chat);

    // The host read the chat just before Bruno entered, and the messages just after.
    server.staleOnce(chat, 'host', ['host', 'anna']);
    await host.sync(chat);

    expect(await bruno.sync(chat)).toBe('ready');
    expect(server.chats.get(chat)!.messages.filter((m) => m.kind === 'Commit')).toHaveLength(2);
  }, 30000);
});
