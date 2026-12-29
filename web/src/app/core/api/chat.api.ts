import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  ChatDetail,
  ChatDevice,
  ChatFile,
  ChatMessageList,
  ChatPage,
  ChatPreferences,
  ChatWelcome,
  ClaimedKeyPackage,
  KeyPackageCount,
  KeyPackageUpload,
  SendChatMessageRequest,
  SentChatMessage,
} from './chat.models';

const DEVICES = '/api/v1/chat/devices';
const CHATS = '/api/v1/chats';
const PREFERENCES = '/api/v1/chat/preferences';

/** The chat delivery service: it stores and relays MLS messages it cannot read. */
@Injectable({ providedIn: 'root' })
export class ChatApi {
  private readonly http = inject(HttpClient);

  registerDevice(signaturePublicKey: string): Promise<ChatDevice> {
    return firstValueFrom(this.http.post<ChatDevice>(DEVICES, { signaturePublicKey }));
  }

  devices(): Promise<readonly ChatDevice[]> {
    return firstValueFrom(this.http.get<readonly ChatDevice[]>(DEVICES));
  }

  countKeyPackages(deviceId: string): Promise<KeyPackageCount> {
    return firstValueFrom(this.http.get<KeyPackageCount>(`${DEVICES}/${deviceId}/key-packages`));
  }

  uploadKeyPackages(deviceId: string, keyPackages: readonly KeyPackageUpload[]): Promise<KeyPackageCount> {
    return firstValueFrom(this.http.post<KeyPackageCount>(`${DEVICES}/${deviceId}/key-packages`, { keyPackages }));
  }

  welcomes(deviceId: string): Promise<readonly ChatWelcome[]> {
    return firstValueFrom(this.http.get<readonly ChatWelcome[]>(`${DEVICES}/${deviceId}/welcomes`));
  }

  /** The browser loses its keys' place in every chat: it is removed from the groups at their next sync. */
  removeDevice(deviceId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${DEVICES}/${deviceId}`));
  }

  acknowledgeWelcome(deviceId: string, welcomeId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${DEVICES}/${deviceId}/welcomes/${welcomeId}`));
  }

  list(page: number): Promise<ChatPage> {
    return firstValueFrom(this.http.get<ChatPage>(CHATS, { params: { page } }));
  }

  start(userId: string): Promise<ChatDetail> {
    return firstValueFrom(this.http.post<ChatDetail>(CHATS, { userId }));
  }

  get(chatId: string): Promise<ChatDetail> {
    return firstValueFrom(this.http.get<ChatDetail>(`${CHATS}/${chatId}`));
  }

  claimKeyPackages(chatId: string, deviceIds: readonly string[]): Promise<readonly ClaimedKeyPackage[]> {
    return firstValueFrom(this.http.post<readonly ClaimedKeyPackage[]>(`${CHATS}/${chatId}/key-packages/claim`, { deviceIds }));
  }

  send(chatId: string, request: SendChatMessageRequest): Promise<SentChatMessage> {
    return firstValueFrom(this.http.post<SentChatMessage>(`${CHATS}/${chatId}/messages`, request));
  }

  messages(chatId: string, afterSeq: number, limit: number): Promise<ChatMessageList> {
    return firstValueFrom(this.http.get<ChatMessageList>(`${CHATS}/${chatId}/messages`, { params: { afterSeq, limit } }));
  }

  markRead(chatId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${CHATS}/${chatId}/read`, null));
  }

  typing(chatId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${CHATS}/${chatId}/typing`, null));
  }

  preferences(): Promise<ChatPreferences> {
    return firstValueFrom(this.http.get<ChatPreferences>(PREFERENCES));
  }

  savePreferences(preferences: ChatPreferences): Promise<ChatPreferences> {
    return firstValueFrom(this.http.put<ChatPreferences>(PREFERENCES, preferences));
  }

  uploadFile(chatId: string, bytes: Uint8Array): Promise<ChatFile> {
    const body = new Blob([bytes as BlobPart], { type: 'application/octet-stream' });
    return firstValueFrom(this.http.post<ChatFile>(`${CHATS}/${chatId}/files`, body));
  }

  async downloadFile(chatId: string, fileId: string): Promise<Uint8Array> {
    const buffer = await firstValueFrom(this.http.get(`${CHATS}/${chatId}/files/${fileId}`, { responseType: 'arraybuffer' }));
    return new Uint8Array(buffer);
  }
}
