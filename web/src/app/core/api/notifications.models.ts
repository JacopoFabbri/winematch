/** Mirrors the gateway's notification DTOs (`/api/v1/notifications`). */

export type NotificationType =
  | 'ChatStarted'
  | 'ChatBecamePermanent'
  | 'LikeReceived'
  | 'FollowRequested'
  | 'PostTagged'
  | 'PostCommented'
  | 'PostLiked';

export const NOTIFICATION_TYPES: readonly NotificationType[] = [
  'ChatStarted',
  'ChatBecamePermanent',
  'LikeReceived',
  'FollowRequested',
  'PostTagged',
  'PostCommented',
  'PostLiked',
];

export interface AppNotification {
  readonly id: string;
  readonly type: NotificationType;
  readonly actorId: string;
  /** Null: the profile no longer exists. */
  readonly actorName: string | null;
  readonly chatId: string | null;
  /** Tags, comments and likes of posts. */
  readonly postId: string | null;
  readonly createdAt: string;
  readonly readAt: string | null;
}

export interface NotificationPage {
  readonly items: readonly AppNotification[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
  readonly unread: number;
}

export interface NotificationChannels {
  readonly type: NotificationType;
  readonly inApp: boolean;
  readonly push: boolean;
  readonly email: boolean;
}

export interface NotificationPreferences {
  readonly language: string;
  readonly hasEmail: boolean;
  readonly pushSubscriptions: number;
  readonly items: readonly NotificationChannels[];
}

export interface SaveNotificationPreferences {
  readonly language: string;
  readonly items: readonly NotificationChannels[];
}
