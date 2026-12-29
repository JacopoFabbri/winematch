import { HttpErrorResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Subject } from 'rxjs';
import {
  AuthenticationService,
  CiphersuiteImpl,
  ClientState,
  CredentialBatchItem,
  KeyPackage,
  MlsContext,
  Proposal,
  base64ToBytes,
  bytesToBase64,
  clientStateDecoder,
  clientStateEncoder,
  createApplicationMessage,
  createCommit,
  createGroup,
  decode,
  defaultCredentialTypes,
  defaultProposalTypes,
  encode,
  generateKeyPackageWithKey,
  generateSignatureKeyPair,
  getCiphersuiteImpl,
  joinGroup,
  keyPackageDecoder,
  keyPackageEncoder,
  mlsMessageDecoder,
  mlsMessageEncoder,
  nodeTypes,
  privateKeyPackageDecoder,
  privateKeyPackageEncoder,
  processKeyPackage,
  processMessage,
  protocolVersions,
  wireformats,
  zeroOutUint8Array,
} from 'ts-mls';
import { ChatApi } from '../api/chat.api';
import { ChatDetail, ChatDevice, ChatWelcome, KeyPackageUpload, SendChatMessageRequest, WelcomeUpload } from '../api/chat.models';
import { AuthService } from '../auth/auth.service';
import { ChatContent, encodeContent, parseContent } from './chat-content';
import { GroupDevice, safetyCodeOf } from './safety-code';
import { CHAT_LOCK, CHAT_STORE_FACTORY, ChatStore, StoredDevice, StoredGroup, StoredKeyPackage, StoredMessage } from './chat-store';

/** No extra dependencies: X25519, AES-128-GCM, SHA-256, Ed25519 (RFC 9420, suite 1). */
const CIPHER_SUITE = 'MLS_128_DHKEMX25519_AES128GCM_SHA256_Ed25519';
/** Below this many key packages on the server, the device publishes a new batch. */
const KEY_PACKAGE_LOW = 5;
const KEY_PACKAGE_BATCH = 20;
const MESSAGE_PAGE = 200;
/** The most key packages the server hands out, and welcomes it takes, at once: a larger group grows in more commits. */
const MAX_ADDED = 100;
/** In a group somebody's commit may come first more than once. */
const SEND_ATTEMPTS = 4;
const EPOCH_CONFLICT = 'CHAT_EPOCH_CONFLICT';
const DEVICE_NOT_FOUND = 'DEVICE_NOT_FOUND';

/** The safety code of a chat now, and what the user knows about it. */
export interface ChatSafety {
  readonly code: string;
  /** Different from the one the user last saw on this browser: somebody's devices changed. */
  readonly changed: boolean;
  /** The user compared this very code with the other person. */
  readonly verified: boolean;
}

/** What this device can do in a chat. */
export type ChatReadiness = 'ready' | 'waiting';

interface Session {
  readonly userId: string;
  readonly store: ChatStore;
  readonly device: StoredDevice;
}

interface Group {
  state: ClientState;
  lastSeq: number;
  epochBase: number;
  joinedSeq: number;
}

/**
 * End-to-end encrypted chats with MLS (RFC 9420, ts-mls). Every browser is a device with its own keys; a chat is an
 * MLS group of the participants' devices. The server only relays ciphertext and keeps the epoch order: a commit is
 * accepted only at the current epoch, so two devices never fork the group.
 *
 * History is per device (as in Signal): a device reads only what was sent after it joined the group. The sender
 * cannot decrypt its own messages, so it keeps their plaintext here when it sends them.
 *
 * A device without the group that wants to write makes the group again (a reset) at the current server epoch and
 * welcomes every device of the chat: so a chat never gets stuck when all the devices that were in it are gone
 * (browser data cleared). The devices still in the old group move to the new one from their welcome, keeping the
 * messages they already stored.
 *
 * The chat of an event is a group whose people change: who enters reads from there on, who leaves is removed by the
 * first device of the others that syncs (until then the server already refuses them the messages).
 *
 * Trust: the device keys come from the server's directory (the chat's devices), checked on every credential. A
 * dishonest server could list a device of its own: the safety code (see safety-code.ts) is how two people find out,
 * comparing it by voice or QR, and a change of it is always shown. It does not protect from a server that also sends
 * altered JavaScript.
 */
@Injectable({ providedIn: 'root' })
export class ChatEngine {
  private readonly api = inject(ChatApi);
  private readonly auth = inject(AuthService);
  private readonly openStore = inject(CHAT_STORE_FACTORY);
  private readonly lock = inject(CHAT_LOCK);
  private suite: Promise<CiphersuiteImpl> | null = null;
  private session: Promise<Session> | null = null;
  private sessionUser: string | null = null;

  /** A chat whose stored messages changed (new, decrypted, sent). */
  readonly changed = new Subject<string>();

  /** Registers this browser as a device (once) and keeps its key packages published. */
  ready(): Promise<Session> {
    const userId = this.auth.user().userId;
    if (!userId) {
      return Promise.reject(new Error('Not signed in.'));
    }

    if (!this.session || this.sessionUser !== userId) {
      this.sessionUser = userId;
      this.session = this.lock(`device-${userId}`, () => this.openSession(userId));
      this.session.catch(() => {
        this.session = null;
      });
    }

    return this.session;
  }

  deviceId(): Promise<string> {
    return this.ready().then((session) => session.device.deviceId);
  }

  async messages(chatId: string): Promise<readonly StoredMessage[]> {
    const session = await this.ready();
    return session.store.messages(chatId);
  }

  /** Joins from pending welcomes, applies the new messages and adds or removes devices. */
  async sync(chatId: string): Promise<ChatReadiness> {
    const session = await this.ready();
    return this.forgetIfGone(this.lock(`chat-${session.userId}-${chatId}`, () => this.syncLocked(session, chatId)));
  }

  /** Throws when the device is still waiting to be added to the chat. */
  async send(chatId: string, content: ChatContent): Promise<StoredMessage> {
    const session = await this.ready();
    const message = await this.forgetIfGone(this.lock(`chat-${session.userId}-${chatId}`, () => this.sendLocked(session, chatId, content)));
    this.changed.next(chatId);
    return message;
  }

  /**
   * Null while there is nothing to compare: this browser is not in the group, or only one person is. The first code
   * is taken as known; from then on a different one is `changed` until the user acknowledges it.
   */
  async safety(chatId: string): Promise<ChatSafety | null> {
    const session = await this.ready();
    return this.lock(`safety-${session.userId}-${chatId}`, async () => {
      const group = await this.loadGroup(session, chatId);
      const devices = group ? groupDevicesOf(group.state) : [];
      if (new Set(devices.map((d) => d.userId)).size < 2) {
        return null;
      }

      const code = await safetyCodeOf(devices);
      const known = await session.store.safety(chatId);
      if (!known) {
        await session.store.saveSafety(chatId, { code, verified: false });
      }

      const changed = known !== undefined && known.code !== code;
      return { code, changed, verified: !changed && known?.verified === true };
    });
  }

  /** The user saw `code` (the one shown to them, not the current one: it may have changed again meanwhile). */
  async acknowledgeSafety(chatId: string, code: string, verified: boolean): Promise<void> {
    const session = await this.ready();
    await this.lock(`safety-${session.userId}-${chatId}`, () => session.store.saveSafety(chatId, { code, verified }));
  }

  /** The device was removed (from another browser): the next call registers this browser again. */
  private async forgetIfGone<T>(work: Promise<T>): Promise<T> {
    try {
      return await work;
    } catch (error) {
      if (isDeviceGone(error)) {
        this.session = null;
      }

      throw error;
    }
  }

  private async openSession(userId: string): Promise<Session> {
    const suite = await this.cipherSuite();
    const store = await this.openStore(userId);
    let device = await store.device();
    if (device && !(await this.isRegistered(device.deviceId))) {
      // Removed from the account (or the server lost it): its keys are useless, start again.
      await store.clear();
      device = undefined;
    }

    if (!device) {
      const keys = await generateSignatureKeyPair(suite);
      const registered = await this.api.registerDevice(bytesToBase64(keys.publicKey));
      device = { deviceId: registered.deviceId, signKey: keys.signKey, publicKey: keys.publicKey };
      await store.saveDevice(device);
    }

    const session = { userId, store, device };
    await this.refillKeyPackages(session);
    return session;
  }

  private async isRegistered(deviceId: string): Promise<boolean> {
    const devices = await this.api.devices();
    return devices.some((d) => d.deviceId === deviceId);
  }

  private async refillKeyPackages(session: Session): Promise<void> {
    const count = await this.api.countKeyPackages(session.device.deviceId);
    const fresh = count.available < KEY_PACKAGE_LOW ? KEY_PACKAGE_BATCH : 0;
    const packages: StoredKeyPackage[] = [];
    for (let i = 0; i < fresh; i++) {
      packages.push(await this.newKeyPackage(session, false));
    }

    if (!count.hasLastResort) {
      packages.push(await this.newKeyPackage(session, true));
    }

    if (packages.length === 0) {
      return;
    }

    // The private parts first: a published package whose private key is lost would make its welcome unreadable.
    await session.store.saveKeyPackages(packages);
    const uploads: KeyPackageUpload[] = packages.map((p) => ({
      id: p.id,
      data: bytesToBase64(keyPackageMessage(decode(keyPackageDecoder, p.publicPackage)!)),
      isLastResort: p.lastResort,
    }));
    await this.api.uploadKeyPackages(session.device.deviceId, uploads);
  }

  private async newKeyPackage(session: Session, lastResort: boolean): Promise<StoredKeyPackage> {
    const generated = await generateKeyPackageWithKey({
      credential: credentialOf(session.userId, session.device.deviceId),
      signatureKeyPair: { signKey: session.device.signKey, publicKey: session.device.publicKey },
      cipherSuite: await this.cipherSuite(),
    });
    return {
      id: crypto.randomUUID(),
      publicPackage: encode(keyPackageEncoder, generated.publicPackage),
      privatePackage: encode(privateKeyPackageEncoder, generated.privatePackage),
      lastResort,
    };
  }

  private async syncLocked(session: Session, chatId: string): Promise<ChatReadiness> {
    const detail = await this.api.get(chatId);
    const context = await this.contextFor(detail);
    await this.joinFromWelcomes(session, chatId, context);
    const group = await this.loadGroup(session, chatId);
    if (!group) {
      return 'waiting';
    }

    await this.pull(session, chatId, group, context);
    await this.reconcileDevices(session, detail, group, context);
    return 'ready';
  }

  private async sendLocked(session: Session, chatId: string, content: ChatContent): Promise<StoredMessage> {
    let detail = await this.api.get(chatId);
    let context = await this.contextFor(detail);
    await this.joinFromWelcomes(session, chatId, context);
    let group = await this.loadGroup(session, chatId);
    for (let attempt = 0; !group && attempt < 2; attempt++) {
      group = await this.createGroup(session, detail, context);
      if (!group) {
        // Another device committed first (maybe creating the group): its welcome may be the way in.
        detail = await this.api.get(chatId);
        context = await this.contextFor(detail);
        await this.joinFromWelcomes(session, chatId, context);
        group = await this.loadGroup(session, chatId);
      }
    }

    if (!group) {
      throw new ChatWaitingError();
    }

    await this.pull(session, chatId, group, context);
    await this.reconcileDevices(session, detail, group, context);
    for (let attempt = 0; ; attempt++) {
      const created = await createApplicationMessage({ context, state: group.state, message: encodeContent(content) });
      created.consumed.forEach(zeroOutUint8Array);
      // Saved before sending: a key generation is never used twice, even if the request fails.
      const epoch = serverEpochOf(group);
      group.state = created.newState;
      await this.saveGroup(session, chatId, group, []);
      try {
        const sent = await this.api.send(chatId, {
          deviceId: session.device.deviceId,
          kind: 'Application',
          epoch,
          data: bytesToBase64(encode(mlsMessageEncoder, created.message)),
        });
        const message: StoredMessage = { chatId, seq: sent.seq, senderUserId: session.userId, sentAt: sent.sentAt, content };
        await session.store.saveMessage(message);
        return message;
      } catch (error) {
        if (attempt + 1 >= SEND_ATTEMPTS || codeOf(error) !== EPOCH_CONFLICT) {
          throw error;
        }

        // A commit arrived meanwhile: apply it (or move to a group made again) and encrypt in the new epoch.
        detail = await this.api.get(chatId);
        context = await this.contextFor(detail);
        await this.joinFromWelcomes(session, chatId, context);
        group = (await this.loadGroup(session, chatId)) ?? group;
        await this.pull(session, chatId, group, context);
      }
    }
  }

  /**
   * The first device to write creates the MLS group and claims epoch 0 on the server with a commit. A device without
   * the group in a chat that already has one does the same at the current epoch (reset).
   */
  private async createGroup(session: Session, detail: ChatDetail, context: MlsContext): Promise<Group | null> {
    const own = await this.newKeyPackage(session, false);
    const state = await createGroup({
      context,
      groupId: new TextEncoder().encode(detail.chat.id),
      keyPackage: decode(keyPackageDecoder, own.publicPackage)!,
      privateKeyPackage: decode(privateKeyPackageDecoder, own.privatePackage)!,
    });
    const group: Group = { state, lastSeq: 0, epochBase: detail.chat.epoch, joinedSeq: 0 };
    const seq = await this.commitDevices(session, detail, group, context, true);
    if (seq === null) {
      return null;
    }

    // Messages before the new group belong to the old one: this device could never read them.
    group.lastSeq = seq;
    group.joinedSeq = seq;
    await this.saveGroup(session, detail.chat.id, group, []);
    return group;
  }

  private async joinFromWelcomes(session: Session, chatId: string, context: MlsContext): Promise<void> {
    const welcomes = await this.api.welcomes(session.device.deviceId);
    for (const welcome of welcomes) {
      if (welcome.chatId !== chatId) {
        continue;
      }

      await this.join(session, welcome, context);
      await this.api.acknowledgeWelcome(session.device.deviceId, welcome.id);
    }
  }

  private async join(session: Session, welcome: ChatWelcome, context: MlsContext): Promise<void> {
    const keyPackage = await session.store.keyPackage(welcome.keyPackageId);
    const current = await session.store.group(welcome.chatId);
    if (!keyPackage || (current && (current.joinedSeq ?? 0) >= welcome.commitSeq)) {
      return;
    }

    const message = decode(mlsMessageDecoder, base64ToBytes(welcome.data));
    if (!message || message.wireformat !== wireformats.mls_welcome) {
      return;
    }

    const old = await this.loadGroup(session, welcome.chatId);
    if (old) {
      // The group was made again: what was sent in the old one and not read yet is readable only with the old keys.
      await this.pull(session, welcome.chatId, old, context, welcome.commitSeq);
    }

    try {
      const state = await joinGroup({
        context,
        welcome: message.welcome,
        keyPackage: decode(keyPackageDecoder, keyPackage.publicPackage)!,
        privateKeys: decode(privateKeyPackageDecoder, keyPackage.privatePackage)!,
      });
      // Messages before the commit that added this device stay unreadable here: history is per device.
      // After the commit the server is at commitEpoch + 1, the group at its own MLS epoch.
      const epochBase = welcome.commitEpoch + 1 - Number(state.groupContext.epoch);
      await this.saveGroup(session, welcome.chatId, { state, lastSeq: welcome.commitSeq, epochBase, joinedSeq: welcome.commitSeq }, []);
    } catch {
      return;
    } finally {
      if (!keyPackage.lastResort) {
        await session.store.deleteKeyPackage(keyPackage.id);
      }
    }

    this.changed.next(welcome.chatId);
  }

  /** Applies the messages after the last one read, up to `before` (excluded) when given. */
  private async pull(session: Session, chatId: string, group: Group, context: MlsContext, before = Number.POSITIVE_INFINITY): Promise<void> {
    let more = true;
    while (more && !isRemoved(group.state)) {
      const page = await this.api.messages(chatId, group.lastSeq, MESSAGE_PAGE);
      const received: StoredMessage[] = [];
      for (const item of page.items) {
        if (item.seq >= before || isRemoved(group.state)) {
          // Out of the group: what follows was never meant for this device, it is not even shown as unreadable.
          break;
        }

        group.lastSeq = item.seq;
        if (item.senderDeviceId === session.device.deviceId) {
          // Own commits were applied when sent; own messages were stored in clear when sent.
          continue;
        }

        const decoded = decode(mlsMessageDecoder, base64ToBytes(item.data));
        const unreadable: StoredMessage = { chatId, seq: item.seq, senderUserId: item.senderUserId, sentAt: item.sentAt, content: null };
        if (!decoded || (decoded.wireformat !== wireformats.mls_private_message && decoded.wireformat !== wireformats.mls_public_message)) {
          if (item.kind === 'Application') {
            received.push(unreadable);
          }

          continue;
        }

        try {
          const result = await processMessage({ context, state: group.state, message: decoded });
          group.state = result.newState;
          result.consumed.forEach(zeroOutUint8Array);
          if (result.kind === 'applicationMessage') {
            received.push({ ...unreadable, content: parseContent(result.message) });
          }
        } catch {
          if (item.kind === 'Application') {
            received.push(unreadable);
          }
        }
      }

      await this.saveGroup(session, chatId, group, received);
      if (received.length > 0) {
        this.changed.next(chatId);
      }

      more = page.hasMore && group.lastSeq + 1 < before;
    }
  }

  /** Every device of the participants is in the group, and only those: new devices are added, removed ones dropped. */
  private async reconcileDevices(session: Session, detail: ChatDetail, group: Group, context: MlsContext): Promise<void> {
    for (let attempt = 0; attempt < 2 && !isRemoved(group.state) && differs(detail, group.state); attempt++) {
      // Read again after the commits just applied: with an older list this device would undo the change of another one.
      const fresh = await this.api.get(detail.chat.id);
      if ((await this.commitDevices(session, fresh, group, context, false)) !== null) {
        return;
      }

      await this.pull(session, detail.chat.id, group, context);
    }
  }

  /**
   * The seq of the commit sent (0: nothing to commit), or null when another commit came first (the caller pulls it
   * and may try again).
   */
  private async commitDevices(session: Session, detail: ChatDetail, group: Group, context: MlsContext, always: boolean): Promise<number | null> {
    const members = membersOf(group.state);
    const wanted = new Map(detail.devices.map((d) => [identityOf(d.userId, d.deviceId), d] as const));
    const missing = [...wanted.values()].filter((d) => !members.has(identityOf(d.userId, d.deviceId))).slice(0, MAX_ADDED);
    const proposals: Proposal[] = [];
    for (const [identity, leafIndex] of members) {
      if (!wanted.has(identity) && identity !== identityOf(session.userId, session.device.deviceId)) {
        proposals.push({ proposalType: defaultProposalTypes.remove, remove: { removed: leafIndex } });
      }
    }

    const strict = await this.contextFor(detail, true);
    const claimed = missing.length > 0 ? await this.api.claimKeyPackages(detail.chat.id, missing.map((d) => d.deviceId)) : [];
    const added: { deviceId: string; keyPackageId: string }[] = [];
    for (const item of claimed) {
      const message = decode(mlsMessageDecoder, base64ToBytes(item.data));
      if (!message || message.wireformat !== wireformats.mls_key_package) {
        continue;
      }

      try {
        proposals.push(await processKeyPackage({ context: strict, state: group.state, keyPackage: message.keyPackage }));
        added.push({ deviceId: item.deviceId, keyPackageId: item.keyPackageId });
      } catch {
        // A key package that does not match the directory is skipped, never added.
      }
    }

    if (proposals.length === 0 && !always) {
      return 0;
    }

    const epoch = serverEpochOf(group);
    const commit = await createCommit({ context, state: group.state, extraProposals: proposals, ratchetTreeExtension: true });
    const welcome = commit.welcome ? bytesToBase64(encode(mlsMessageEncoder, commit.welcome)) : null;
    const welcomes: WelcomeUpload[] = welcome ? added.map((a) => ({ ...a, data: welcome })) : [];
    const request: SendChatMessageRequest = {
      deviceId: session.device.deviceId,
      kind: 'Commit',
      epoch,
      data: bytesToBase64(encode(mlsMessageEncoder, commit.commit)),
      welcomes,
    };
    let seq: number;
    try {
      seq = (await this.api.send(detail.chat.id, request)).seq;
    } catch (error) {
      if (codeOf(error) !== EPOCH_CONFLICT) {
        throw error;
      }

      group.state = commit.newStateOnReject;
      commit.consumedOnReject.forEach(zeroOutUint8Array);
      return null;
    }

    commit.consumed.forEach(zeroOutUint8Array);
    group.state = commit.newState;
    await this.saveGroup(session, detail.chat.id, group, []);
    return seq;
  }

  private async loadGroup(session: Session, chatId: string): Promise<Group | null> {
    const stored = await session.store.group(chatId);
    if (!stored) {
      return null;
    }

    const state = decode(clientStateDecoder, stored.state);
    if (!state) {
      await session.store.deleteGroup(chatId);
      return null;
    }

    if (isRemoved(state)) {
      // Taken out of the group: only a new welcome (or making the group again) lets this device back in.
      return null;
    }

    return { state, lastSeq: stored.lastSeq, epochBase: stored.epochBase ?? 0, joinedSeq: stored.joinedSeq ?? 0 };
  }

  private saveGroup(session: Session, chatId: string, group: Group, messages: readonly StoredMessage[]): Promise<void> {
    const stored: StoredGroup = {
      chatId,
      state: encode(clientStateEncoder, group.state),
      lastSeq: group.lastSeq,
      epochBase: group.epochBase,
      joinedSeq: group.joinedSeq,
    };
    return session.store.saveGroup(stored, messages);
  }

  /**
   * Credentials are checked against the chat's device directory: identity "user:device" and its signature key.
   * Strict (this device adds someone): the device must be in the directory. Otherwise (a commit or welcome of another
   * member): a device no longer listed is accepted if it belongs to a participant, because the member who added it
   * checked it strictly; the next sync removes it from the group. In the chat of an event people leave, and their
   * devices are still in the commits before: there also a device of nobody listed is accepted, for the same reason.
   */
  private async contextFor(detail: ChatDetail, strict = false): Promise<MlsContext> {
    const keys = new Map(detail.devices.map((d) => [identityOf(d.userId, d.deviceId), d] as const));
    const participants = new Set(detail.chat.participants.map((p) => p.userId));
    const acceptsUnlisted = (userId: string) => !strict && (!!detail.chat.eventId || participants.has(userId));
    const authService: AuthenticationService = {
      batchSize: 100,
      validateCredentialBatch: async (batches: CredentialBatchItem[][]) => {
        for (const batch of batches) {
          for (const item of batch) {
            const error = checkCredential(item, keys, acceptsUnlisted);
            if (error) {
              return { kind: 'error', error };
            }
          }
        }

        return { kind: 'ok' };
      },
    };
    return { cipherSuite: await this.cipherSuite(), authService };
  }

  private cipherSuite(): Promise<CiphersuiteImpl> {
    this.suite ??= getCiphersuiteImpl(CIPHER_SUITE);
    return this.suite;
  }
}

/** The device must be added by another member first (its own first message cannot be read by the others yet). */
export class ChatWaitingError extends Error {
  constructor() {
    super('This device is waiting to be added to the chat.');
  }
}

export function isDeviceGone(error: unknown): boolean {
  return codeOf(error) === DEVICE_NOT_FOUND;
}

/** The epoch the server expects from this group's next message. */
function serverEpochOf(group: Group): number {
  return group.epochBase + Number(group.state.groupContext.epoch);
}

function credentialOf(userId: string, deviceId: string) {
  return { credentialType: defaultCredentialTypes.basic, identity: new TextEncoder().encode(identityOf(userId, deviceId)) };
}

function identityOf(userId: string, deviceId: string): string {
  return `${userId}:${deviceId}`;
}

function keyPackageMessage(keyPackage: KeyPackage): Uint8Array {
  return encode(mlsMessageEncoder, { keyPackage, wireformat: wireformats.mls_key_package, version: protocolVersions.mls10 });
}

/** Identity → leaf index of every member of the group. */
function membersOf(state: ClientState): Map<string, number> {
  const members = new Map<string, number>();
  const decoder = new TextDecoder();
  state.ratchetTree.forEach((node, index) => {
    if (index % 2 !== 0 || node?.nodeType !== nodeTypes.leaf) {
      return;
    }

    const credential = node.leaf.credential;
    if ('identity' in credential) {
      members.set(decoder.decode(credential.identity), index / 2);
    }
  });
  return members;
}

/** This device was taken out of the group: it can neither read nor write there any more. */
function isRemoved(state: ClientState): boolean {
  return state.groupActiveState.kind === 'removedFromGroup';
}

/** Whether the group holds other devices than the ones of the chat. */
function differs(detail: ChatDetail, state: ClientState): boolean {
  const members = membersOf(state);
  return members.size !== detail.devices.length || detail.devices.some((d) => !members.has(identityOf(d.userId, d.deviceId)));
}

/** Every device the messages of the group are encrypted for. */
function groupDevicesOf(state: ClientState): readonly GroupDevice[] {
  const devices: GroupDevice[] = [];
  const decoder = new TextDecoder();
  for (const node of state.ratchetTree) {
    if (node?.nodeType !== nodeTypes.leaf) {
      continue;
    }

    const credential = node.leaf.credential;
    const identity = 'identity' in credential ? decoder.decode(credential.identity) : '';
    devices.push({ userId: identity.slice(0, identity.lastIndexOf(':')), signaturePublicKey: node.leaf.signaturePublicKey });
  }

  return devices;
}

function checkCredential(item: CredentialBatchItem, keys: ReadonlyMap<string, ChatDevice>, acceptsUnlisted: (userId: string) => boolean): string | null {
  const credential = item.credential;
  if (credential.credentialType !== defaultCredentialTypes.basic || !('identity' in credential)) {
    return 'Only basic credentials.';
  }

  const identity = new TextDecoder().decode(credential.identity);
  const device = keys.get(identity);
  if (!device) {
    const userId = identity.slice(0, identity.lastIndexOf(':'));
    return acceptsUnlisted(userId) ? null : `Unknown device ${identity}.`;
  }

  const expected = base64ToBytes(device.signaturePublicKey);
  const actual = item.signaturePublicKey;
  if (expected.length !== actual.length || expected.some((b, i) => b !== actual[i])) {
    return `Wrong key for ${identity}.`;
  }

  return null;
}

function codeOf(error: unknown): string | null {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    const code = (error.error as Record<string, unknown>)['code'];
    return typeof code === 'string' ? code : null;
  }

  return null;
}
