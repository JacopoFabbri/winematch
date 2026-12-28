/**
 * What travels inside an MLS application message: only the two browsers read it. A photo's bytes are a separate
 * encrypted file; its key and IV travel here.
 */
export type ChatContent = ChatText | ChatPhoto;

export interface ChatText {
  readonly t: 'text';
  readonly body: string;
}

export interface ChatPhoto {
  readonly t: 'photo';
  readonly fileId: string;
  /** AES-GCM key and IV, base64. */
  readonly key: string;
  readonly iv: string;
  readonly width: number;
  readonly height: number;
  readonly mime: string;
}

export const MAX_TEXT_LENGTH = 4000;

/** A message received from someone else: anything not matching the known shapes is unreadable, never trusted. */
export function parseContent(bytes: Uint8Array): ChatContent | null {
  let value: unknown;
  try {
    value = JSON.parse(new TextDecoder().decode(bytes));
  } catch {
    return null;
  }

  if (!value || typeof value !== 'object') {
    return null;
  }

  const record = value as Record<string, unknown>;
  if (record['t'] === 'text' && typeof record['body'] === 'string') {
    return { t: 'text', body: record['body'].slice(0, MAX_TEXT_LENGTH) };
  }

  if (
    record['t'] === 'photo' &&
    typeof record['fileId'] === 'string' &&
    typeof record['key'] === 'string' &&
    typeof record['iv'] === 'string' &&
    typeof record['width'] === 'number' &&
    typeof record['height'] === 'number' &&
    (record['mime'] === 'image/jpeg' || record['mime'] === 'image/webp')
  ) {
    return {
      t: 'photo',
      fileId: record['fileId'],
      key: record['key'],
      iv: record['iv'],
      width: record['width'],
      height: record['height'],
      mime: record['mime'],
    };
  }

  return null;
}

export function encodeContent(content: ChatContent): Uint8Array {
  return new TextEncoder().encode(JSON.stringify(content));
}
