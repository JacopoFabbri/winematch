/** Mirrors the gateway's chat DTOs (`/api/v1/chat/devices`, `/api/v1/chats`). Byte arrays travel as base64. */

export type ChatStatus = 'Temporary' | 'Permanent';
export type ChatMessageKind = 'Application' | 'Commit';

export interface ChatDevice {
  readonly deviceId: string;
  readonly userId: string;
  readonly signaturePublicKey: string;
  readonly createdAt: string;
  readonly lastSeenAt: string;
}

export interface KeyPackageCount {
  readonly available: number;
  readonly hasLastResort: boolean;
}

export interface KeyPackageUpload {
  readonly id: string;
  readonly data: string;
  readonly isLastResort: boolean;
}

export interface ClaimedKeyPackage {
  readonly deviceId: string;
  readonly userId: string;
  readonly keyPackageId: string;
  readonly data: string;
}

export interface ChatWelcome {
  readonly id: string;
  readonly chatId: string;
  readonly keyPackageId: string;
  readonly commitSeq: number;
  /** The server epoch the commit was sent at. */
  readonly commitEpoch: number;
  readonly data: string;
}

export interface ChatParticipant {
  readonly userId: string;
  /** Null: the profile no longer exists. */
  readonly displayName: string | null;
  readonly lastReadAt: string | null;
  /** In the chat of an event: one of the two blocked the other, their messages are not shown. */
  readonly hidden?: boolean;
}

export interface Chat {
  readonly id: string;
  readonly status: ChatStatus;
  readonly startedBy: string;
  readonly participants: readonly ChatParticipant[];
  readonly createdAt: string;
  readonly expiresAt: string | null;
  readonly lastMessageAt: string | null;
  /** The MLS epoch the next message must carry. */
  readonly epoch: number;
  readonly unread: number;
  /** Only in the group chat of an event, with its title; `startedBy` is the organizer. */
  readonly eventId?: string | null;
  readonly title?: string | null;
}

/** An event sent in the chat from the pool: outside the encrypted messages, shown above them. */
export interface ChatEvent {
  readonly eventId: string;
  readonly senderUserId: string;
  readonly sentAt: string;
}

export interface ChatDetail {
  readonly chat: Chat;
  readonly devices: readonly ChatDevice[];
  readonly events?: readonly ChatEvent[];
}

export interface ChatPage {
  readonly items: readonly Chat[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

export interface ChatMessage {
  readonly seq: number;
  readonly kind: ChatMessageKind;
  readonly senderUserId: string;
  readonly senderDeviceId: string;
  readonly epoch: number;
  readonly data: string;
  readonly sentAt: string;
}

export interface ChatMessageList {
  readonly items: readonly ChatMessage[];
  readonly hasMore: boolean;
}

export interface WelcomeUpload {
  readonly deviceId: string;
  readonly keyPackageId: string;
  readonly data: string;
}

export interface SendChatMessageRequest {
  readonly deviceId: string;
  readonly kind: ChatMessageKind;
  readonly epoch: number;
  readonly data: string;
  readonly welcomes?: readonly WelcomeUpload[];
}

export interface SentChatMessage {
  readonly seq: number;
  readonly sentAt: string;
  readonly chat: Chat;
}

/** For all the chats of the user; they work both ways: turned off, the others' are not shown either. */
export interface ChatPreferences {
  readonly readReceipts: boolean;
  readonly typingIndicators: boolean;
}

export interface ChatFile {
  readonly fileId: string;
  readonly size: number;
}
