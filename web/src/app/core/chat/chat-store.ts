import { InjectionToken } from '@angular/core';
import { ChatContent } from './chat-content';

/** This browser's chat device: its id on the server and its MLS signature key pair (the private key never leaves). */
export interface StoredDevice {
  readonly deviceId: string;
  readonly signKey: Uint8Array;
  readonly publicKey: Uint8Array;
}

/** A key package published for others to add this device; the private part opens the welcome that uses it. */
export interface StoredKeyPackage {
  readonly id: string;
  readonly publicPackage: Uint8Array;
  readonly privatePackage: Uint8Array;
  readonly lastResort: boolean;
}

/** The MLS group state of a chat on this device and the last server message it has applied. */
export interface StoredGroup {
  readonly chatId: string;
  readonly state: Uint8Array;
  readonly lastSeq: number;
  /** Server epoch = epochBase + MLS epoch: a group made again (reset) starts from MLS epoch 0 at a later server epoch. */
  readonly epochBase?: number;
  /** The commit that created this group or added this device: a welcome for a later commit is a newer group. */
  readonly joinedSeq?: number;
}

/** A decrypted message (or one this device cannot read: <c>content</c> null). Kept only on this device. */
export interface StoredMessage {
  readonly chatId: string;
  readonly seq: number;
  readonly senderUserId: string;
  readonly sentAt: string;
  readonly content: ChatContent | null;
}

/** The safety code of a chat the user last saw here, and whether they compared it with the other person. */
export interface StoredSafety {
  readonly code: string;
  readonly verified: boolean;
}

/** The private chat data of one user on this browser. */
export interface ChatStore {
  device(): Promise<StoredDevice | undefined>;
  saveDevice(device: StoredDevice): Promise<void>;
  keyPackage(id: string): Promise<StoredKeyPackage | undefined>;
  saveKeyPackages(packages: readonly StoredKeyPackage[]): Promise<void>;
  deleteKeyPackage(id: string): Promise<void>;
  group(chatId: string): Promise<StoredGroup | undefined>;
  /** The group and the messages it produced, together: a crash never leaves one without the other. */
  saveGroup(group: StoredGroup, messages: readonly StoredMessage[]): Promise<void>;
  deleteGroup(chatId: string): Promise<void>;
  messages(chatId: string): Promise<readonly StoredMessage[]>;
  saveMessage(message: StoredMessage): Promise<void>;
  safety(chatId: string): Promise<StoredSafety | undefined>;
  saveSafety(chatId: string, safety: StoredSafety): Promise<void>;
  /** Everything: the device was removed from the account. */
  clear(): Promise<void>;
}

export type ChatStoreFactory = (userId: string) => Promise<ChatStore>;

/** Runs <c>task</c> alone for <c>name</c>, also across the tabs of this browser. */
export type ChatLock = <T>(name: string, task: () => Promise<T>) => Promise<T>;

export const CHAT_STORE_FACTORY = new InjectionToken<ChatStoreFactory>('CHAT_STORE_FACTORY', {
  providedIn: 'root',
  factory: () => openIndexedDbChatStore,
});

export const CHAT_LOCK = new InjectionToken<ChatLock>('CHAT_LOCK', {
  providedIn: 'root',
  factory: () => browserLock,
});

const DB_VERSION = 1;
const KV = 'kv';
const KEY_PACKAGES = 'keyPackages';
const GROUPS = 'groups';
const MESSAGES = 'messages';
const DEVICE_KEY = 'device';
const SAFETY_KEY = 'safety-';

/** One database per account: two accounts on the same browser never share keys. */
export async function openIndexedDbChatStore(userId: string): Promise<ChatStore> {
  const db = await new Promise<IDBDatabase>((resolve, reject) => {
    const request = indexedDB.open(`winematch-chat-${userId}`, DB_VERSION);
    request.onupgradeneeded = () => {
      const database = request.result;
      database.createObjectStore(KV);
      database.createObjectStore(KEY_PACKAGES, { keyPath: 'id' });
      database.createObjectStore(GROUPS, { keyPath: 'chatId' });
      const messages = database.createObjectStore(MESSAGES, { keyPath: ['chatId', 'seq'] });
      messages.createIndex('chatId', 'chatId');
    };
    request.onsuccess = () => resolve(request.result);
    request.onerror = () => reject(request.error);
  });
  return new IndexedDbChatStore(db);
}

class IndexedDbChatStore implements ChatStore {
  constructor(private readonly db: IDBDatabase) {}

  device(): Promise<StoredDevice | undefined> {
    return this.read<StoredDevice>(KV, (store) => store.get(DEVICE_KEY));
  }

  saveDevice(device: StoredDevice): Promise<void> {
    return this.write([KV], (tx) => tx.objectStore(KV).put(device, DEVICE_KEY));
  }

  keyPackage(id: string): Promise<StoredKeyPackage | undefined> {
    return this.read<StoredKeyPackage>(KEY_PACKAGES, (store) => store.get(id));
  }

  saveKeyPackages(packages: readonly StoredKeyPackage[]): Promise<void> {
    return this.write([KEY_PACKAGES], (tx) => {
      for (const item of packages) {
        tx.objectStore(KEY_PACKAGES).put(item);
      }
    });
  }

  deleteKeyPackage(id: string): Promise<void> {
    return this.write([KEY_PACKAGES], (tx) => tx.objectStore(KEY_PACKAGES).delete(id));
  }

  group(chatId: string): Promise<StoredGroup | undefined> {
    return this.read<StoredGroup>(GROUPS, (store) => store.get(chatId));
  }

  saveGroup(group: StoredGroup, messages: readonly StoredMessage[]): Promise<void> {
    return this.write([GROUPS, MESSAGES], (tx) => {
      tx.objectStore(GROUPS).put(group);
      for (const message of messages) {
        tx.objectStore(MESSAGES).put(message);
      }
    });
  }

  deleteGroup(chatId: string): Promise<void> {
    return this.write([GROUPS], (tx) => tx.objectStore(GROUPS).delete(chatId));
  }

  async messages(chatId: string): Promise<readonly StoredMessage[]> {
    const items = await this.read<StoredMessage[]>(MESSAGES, (store) => store.index('chatId').getAll(chatId));
    return [...(items ?? [])].sort((a, b) => a.seq - b.seq);
  }

  saveMessage(message: StoredMessage): Promise<void> {
    return this.write([MESSAGES], (tx) => tx.objectStore(MESSAGES).put(message));
  }

  safety(chatId: string): Promise<StoredSafety | undefined> {
    return this.read<StoredSafety>(KV, (store) => store.get(SAFETY_KEY + chatId));
  }

  saveSafety(chatId: string, safety: StoredSafety): Promise<void> {
    return this.write([KV], (tx) => tx.objectStore(KV).put(safety, SAFETY_KEY + chatId));
  }

  clear(): Promise<void> {
    return this.write([KV, KEY_PACKAGES, GROUPS, MESSAGES], (tx) => {
      for (const name of [KV, KEY_PACKAGES, GROUPS, MESSAGES]) {
        tx.objectStore(name).clear();
      }
    });
  }

  private read<T>(storeName: string, query: (store: IDBObjectStore) => IDBRequest): Promise<T | undefined> {
    return new Promise((resolve, reject) => {
      const request = query(this.db.transaction(storeName, 'readonly').objectStore(storeName));
      request.onsuccess = () => resolve(request.result as T | undefined);
      request.onerror = () => reject(request.error);
    });
  }

  private write(storeNames: string[], work: (tx: IDBTransaction) => void): Promise<void> {
    return new Promise((resolve, reject) => {
      const tx = this.db.transaction(storeNames, 'readwrite');
      work(tx);
      tx.oncomplete = () => resolve();
      tx.onerror = () => reject(tx.error);
      tx.onabort = () => reject(tx.error);
    });
  }
}

const localChains = new Map<string, Promise<unknown>>();

/** Web Locks keep two tabs from advancing the same MLS state at once; without them, a chain in this tab. */
export function browserLock<T>(name: string, task: () => Promise<T>): Promise<T> {
  if (typeof navigator !== 'undefined' && navigator.locks) {
    return navigator.locks.request(`winematch-${name}`, task) as Promise<T>;
  }

  const previous = localChains.get(name) ?? Promise.resolve();
  const next = previous.catch(() => undefined).then(task);
  localChains.set(name, next);
  return next;
}
