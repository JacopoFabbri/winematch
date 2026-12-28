import { inject, Injectable } from '@angular/core';
import { SocialApi } from '../api/social.api';
import { Post } from '../api/social.models';

/** Likes a post or takes the like back, and returns the post with the new state. */
@Injectable({ providedIn: 'root' })
export class PostLikes {
  private readonly api = inject(SocialApi);

  async toggle(post: Post): Promise<Post> {
    const state = await (post.likedByMe ? this.api.unlike(post.id) : this.api.like(post.id));
    return { ...post, likedByMe: state.liked, likeCount: state.likeCount };
  }
}
