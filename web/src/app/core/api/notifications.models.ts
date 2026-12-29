/** Mirrors the gateway's notification DTOs (`/api/v1/notifications`). */

import { ReportTarget } from './moderation.models';

export type NotificationType =
  | 'ChatStarted'
  | 'ChatBecamePermanent'
  | 'LikeReceived'
  | 'FollowRequested'
  | 'PostTagged'
  | 'PostCommented'
  | 'PostLiked'
  | 'EventInvited'
  | 'EventAnswered'
  | 'EventCommented'
  | 'ContentRemoved';

export const NOTIFICATION_TYPES: readonly NotificationType[] = [
  'ChatStarted',
  'ChatBecamePermanent',
  'LikeReceived',
  'FollowRequested',
  'PostTagged',
  'PostCommented',
  'PostLiked',
  'EventInvited',
  'EventAnswered',
  'EventCommented',
  'ContentRemoved',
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
  /** Invitations, answers and comments of events. */
  readonly eventId?: string | null;
  /** Only for `ContentRemoved`: what the moderators removed (the content itself is gone). */
  readonly contentType?: ReportTarget | null;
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
