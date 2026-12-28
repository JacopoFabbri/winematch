import { base64ToBytes, bytesToBase64 } from 'ts-mls';
import { ChatPhoto } from './chat-content';

/** Longest side of a photo sent in a chat: enough for a phone screen, a few hundred KB. */
export const PHOTO_MAX_SIDE = 1600;
const PHOTO_QUALITY = 0.85;
const PHOTO_TYPE = 'image/jpeg';
const KEY_BITS = 256;
const IV_BYTES = 12;

export interface EncryptedPhoto {
  readonly bytes: Uint8Array;
  readonly meta: Omit<ChatPhoto, 't' | 'fileId'>;
}

/** Resizes the photo in the browser (EXIF orientation applied by the decoder) and encrypts it with a fresh key. */
export async function encryptPhoto(file: Blob): Promise<EncryptedPhoto> {
  const bitmap = await createImageBitmap(file, { imageOrientation: 'from-image' });
  const scale = Math.min(1, PHOTO_MAX_SIDE / Math.max(bitmap.width, bitmap.height));
  const width = Math.round(bitmap.width * scale);
  const height = Math.round(bitmap.height * scale);
  const canvas = new OffscreenCanvas(width, height);
  const context = canvas.getContext('2d');
  if (!context) {
    throw new Error('Canvas 2D not available.');
  }

  context.drawImage(bitmap, 0, 0, width, height);
  bitmap.close();
  const jpeg = new Uint8Array(await (await canvas.convertToBlob({ type: PHOTO_TYPE, quality: PHOTO_QUALITY })).arrayBuffer());
  return encryptBytes(jpeg, width, height, PHOTO_TYPE);
}

export async function encryptBytes(plain: Uint8Array, width: number, height: number, mime: string): Promise<EncryptedPhoto> {
  const key = await crypto.subtle.generateKey({ name: 'AES-GCM', length: KEY_BITS }, true, ['encrypt']);
  const iv = crypto.getRandomValues(new Uint8Array(IV_BYTES));
  const cipher = new Uint8Array(await crypto.subtle.encrypt({ name: 'AES-GCM', iv }, key, plain as BufferSource));
  const raw = new Uint8Array(await crypto.subtle.exportKey('raw', key));
  return { bytes: cipher, meta: { key: bytesToBase64(raw), iv: bytesToBase64(iv), width, height, mime } };
}

export async function decryptPhoto(cipher: Uint8Array, photo: Pick<ChatPhoto, 'key' | 'iv'>): Promise<Uint8Array> {
  const key = await crypto.subtle.importKey('raw', base64ToBytes(photo.key) as BufferSource, 'AES-GCM', false, ['decrypt']);
  const plain = await crypto.subtle.decrypt({ name: 'AES-GCM', iv: base64ToBytes(photo.iv) as BufferSource }, key, cipher as BufferSource);
  return new Uint8Array(plain);
}
