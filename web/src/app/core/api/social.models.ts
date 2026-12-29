import { DrinkCategory } from './api.models';

/** Mirrors the gateway's follow, photo and post DTOs (`/api/v1/follows`, `/api/v1/posts`, `/api/v1/feed`). */

export type FollowStatus = 'None' | 'Pending' | 'Accepted';

/** Outgoing: the viewer towards the owner; incoming: the owner towards the viewer. */
export interface Relation {
  readonly outgoing: FollowStatus;
  readonly incoming: FollowStatus;
  readonly canSeePrivate: boolean;
}

export interface FollowCounts {
  readonly followers: number;
  readonly following: number;
  /** Only in the own profile. */
  readonly requests: number | null;
}

export type FollowList = 'requests' | 'followers' | 'following';

export interface FollowUser {
  readonly userId: string;
  readonly displayName: string;
  readonly since: string;
}

/** A user found by name; the city tells apart two people with the same name. */
export interface ProfileMatch {
  readonly userId: string;
  readonly displayName: string;
  readonly cityName: string;
}

export const MIN_NAME_SEARCH = 2;

export interface FollowPage {
  readonly items: readonly FollowUser[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

export interface ProfilePhoto {
  readonly id: string;
  readonly position: number;
  readonly width: number;
  readonly height: number;
  readonly url: string;
  readonly thumbUrl: string;
}

export const MAX_PROFILE_PHOTOS = 6;
/** The gateway refuses larger uploads (PHOTO_TOO_LARGE). */
export const MAX_PHOTO_BYTES = 15 * 1024 * 1024;
export const PHOTO_TYPES = ['image/jpeg', 'image/png', 'image/webp'];

export interface PostUser {
  readonly userId: string;
  /** Null: the profile no longer exists. */
  readonly displayName: string | null;
  readonly avatarUrl: string | null;
}

export interface PostDrink {
  readonly id: string;
  readonly category: DrinkCategory;
  readonly name: string;
  readonly producer: string | null;
}

export interface PostPlace {
  readonly id: string;
  readonly name: string;
  readonly city: string | null;
  readonly countryCode: string | null;
  readonly latitude: number;
  readonly longitude: number;
}

export interface Post {
  readonly id: string;
  readonly author: PostUser;
  readonly drink: PostDrink;
  readonly vintage: number | null;
  readonly score: number | null;
  readonly text: string | null;
  readonly place: PostPlace | null;
  readonly tagged: readonly PostUser[];
  readonly photoUrl: string;
  readonly photoWidth: number;
  readonly photoHeight: number;
  readonly likeCount: number;
  readonly commentCount: number;
  readonly likedByMe: boolean;
  readonly isMine: boolean;
  readonly createdAt: string;
}

export interface PostCursor {
  readonly at: string;
  readonly id: string;
}

export interface PostPage {
  readonly items: readonly Post[];
  readonly next: PostCursor | null;
}

export interface CreatePostRequest {
  readonly drinkId: string;
  readonly vintage: number | null;
  readonly score: number | null;
  readonly text: string | null;
  readonly place: PostPlace | null;
  readonly taggedUserIds: readonly string[];
}

export const POST_TEXT_MAX = 2000;
export const COMMENT_TEXT_MAX = 1000;
export const MAX_TAGS = 10;
export const MIN_VINTAGE = 1800;

export interface PostComment {
  readonly id: string;
  readonly author: PostUser;
  readonly text: string;
  readonly createdAt: string;
  readonly canDelete: boolean;
}

export interface CommentPage {
  readonly items: readonly PostComment[];
  readonly page: number;
  readonly pageSize: number;
  readonly total: number;
}

export interface PostLikeState {
  readonly liked: boolean;
  readonly likeCount: number;
}

export interface Venue {
  readonly id: string;
  readonly name: string;
  readonly city: string | null;
  readonly countryCode: string | null;
  readonly latitude: number;
  readonly longitude: number;
  /** OSM value: wine, bar, pub, restaurant… */
  readonly kind: string | null;
}
