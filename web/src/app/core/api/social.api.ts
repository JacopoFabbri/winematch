import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import {
  CommentPage,
  CreatePostRequest,
  FollowList,
  FollowPage,
  Post,
  PostComment,
  PostCursor,
  PostLikeState,
  PostPage,
  ProfileMatch,
  ProfilePhoto,
  Relation,
  Venue,
} from './social.models';

const FOLLOWS = '/api/v1/follows';
const POSTS = '/api/v1/posts';
const MY_PHOTOS = '/api/v1/profiles/me/photos';

/** Follows, personal photos, posts, likes and comments. */
@Injectable({ providedIn: 'root' })
export class SocialApi {
  private readonly http = inject(HttpClient);

  follow(userId: string): Promise<Relation> {
    return firstValueFrom(this.http.put<Relation>(`${FOLLOWS}/following/${encodeURIComponent(userId)}`, null));
  }

  /** Stops following, or withdraws a request still pending. */
  unfollow(userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${FOLLOWS}/following/${encodeURIComponent(userId)}`));
  }

  list(list: FollowList, page = 1): Promise<FollowPage> {
    return firstValueFrom(this.http.get<FollowPage>(`${FOLLOWS}/${list}`, { params: { page } }));
  }

  accept(userId: string): Promise<void> {
    return firstValueFrom(this.http.post<void>(`${FOLLOWS}/requests/${encodeURIComponent(userId)}/accept`, null));
  }

  decline(userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${FOLLOWS}/requests/${encodeURIComponent(userId)}`));
  }

  removeFollower(userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${FOLLOWS}/followers/${encodeURIComponent(userId)}`));
  }

  /** The people who can be tagged in a post: who follows and is followed back. */
  mutuals(): Promise<FollowPage['items']> {
    return firstValueFrom(this.http.get<FollowPage['items']>(`${FOLLOWS}/mutuals`));
  }

  /** Users by name (at least two letters), a few at a time: to invite someone to an event. */
  search(name: string): Promise<ProfileMatch[]> {
    return firstValueFrom(this.http.get<ProfileMatch[]>('/api/v1/profiles/search', { params: { q: name } }));
  }

  uploadPhoto(file: Blob): Promise<ProfilePhoto> {
    return firstValueFrom(this.http.post<ProfilePhoto>(MY_PHOTOS, file, { headers: { 'Content-Type': file.type || 'application/octet-stream' } }));
  }

  deletePhoto(photoId: string): Promise<ProfilePhoto> {
    return firstValueFrom(this.http.delete<ProfilePhoto>(`${MY_PHOTOS}/${photoId}`));
  }

  makePrimary(photoId: string): Promise<ProfilePhoto[]> {
    return firstValueFrom(this.http.post<ProfilePhoto[]>(`${MY_PHOTOS}/${photoId}/primary`, null));
  }

  /** Multipart: the post as JSON in `post`, the photo in `photo`. */
  createPost(request: CreatePostRequest, photo: File): Promise<Post> {
    const form = new FormData();
    form.append('post', new Blob([JSON.stringify(request)], { type: 'application/json' }));
    form.append('photo', photo, photo.name);
    return firstValueFrom(this.http.post<Post>(POSTS, form));
  }

  feed(before: PostCursor | null): Promise<PostPage> {
    return firstValueFrom(this.http.get<PostPage>('/api/v1/feed', { params: cursorParams(before) }));
  }

  posts(userId: string, before: PostCursor | null): Promise<PostPage> {
    return firstValueFrom(this.http.get<PostPage>(`/api/v1/profiles/${encodeURIComponent(userId)}/posts`, { params: cursorParams(before) }));
  }

  post(postId: string): Promise<Post> {
    return firstValueFrom(this.http.get<Post>(`${POSTS}/${postId}`));
  }

  deletePost(postId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${POSTS}/${postId}`));
  }

  /** The signed-in user takes themselves off a post they are tagged in. */
  untag(postId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${POSTS}/${postId}/tags/me`));
  }

  like(postId: string): Promise<PostLikeState> {
    return firstValueFrom(this.http.put<PostLikeState>(`${POSTS}/${postId}/like`, null));
  }

  unlike(postId: string): Promise<PostLikeState> {
    return firstValueFrom(this.http.delete<PostLikeState>(`${POSTS}/${postId}/like`));
  }

  comments(postId: string, page = 1): Promise<CommentPage> {
    return firstValueFrom(this.http.get<CommentPage>(`${POSTS}/${postId}/comments`, { params: { page } }));
  }

  addComment(postId: string, text: string): Promise<PostComment> {
    return firstValueFrom(this.http.post<PostComment>(`${POSTS}/${postId}/comments`, { text }));
  }

  deleteComment(postId: string, commentId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${POSTS}/${postId}/comments/${commentId}`));
  }

  venues(text: string, lang: string): Promise<Venue[]> {
    return firstValueFrom(this.http.get<Venue[]>('/api/v1/places/venues', { params: { q: text, lang } }));
  }
}

function cursorParams(before: PostCursor | null): HttpParams {
  return before ? new HttpParams().set('beforeAt', before.at).set('beforeId', before.id) : new HttpParams();
}
