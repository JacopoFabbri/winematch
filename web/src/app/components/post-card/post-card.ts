import { Component, computed, inject, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAvatar, UiButton, UiCard, UiChip, UiCover, UiImageTile } from '@jacopofabbri/ui-kit';
import { Post } from '../../core/api/social.models';
import { LanguageService } from '../../core/i18n/languages';
import { CATEGORY_SINGULAR } from '../../core/i18n/drink-labels';

/** A tasting post: author, photo, drink, score, place, tags, likes and comments. Composition of library components. */
@Component({
  selector: 'app-post-card',
  imports: [RouterLink, UiCard, UiAvatar, UiButton, UiChip, UiCover, UiImageTile],
  templateUrl: './post-card.html',
  styleUrl: './post-card.scss',
})
export class PostCard {
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium' });

  readonly post = input.required<Post>();
  /** In a list the card links to the post; on the post page it does not. */
  readonly linked = input(true);
  readonly busy = input(false);
  readonly likeToggled = output<Post>();

  protected readonly authorName = computed(() => this.post().author.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`);
  protected readonly category = computed(() => CATEGORY_SINGULAR[this.post().drink.category]);
  protected readonly date = computed(() => this.dates.format(new Date(this.post().createdAt)));
  protected readonly ratio = computed(() => `${this.post().photoWidth} / ${this.post().photoHeight}`);
  protected readonly photoAlt = computed(() => $localize`:@@post.photoAlt:Foto di ${this.post().drink.name}:drink:`);
  protected readonly place = computed(() => {
    const place = this.post().place;
    return place ? [place.name, place.city].filter(Boolean).join(', ') : null;
  });
  protected readonly likeLabel = computed(() =>
    this.post().likedByMe
      ? $localize`:@@post.unlike:Togli il mi piace (${this.post().likeCount}:count:)`
      : $localize`:@@post.like:Mi piace (${this.post().likeCount}:count:)`,
  );
  protected readonly commentsLabel = computed(() => $localize`:@@post.comments:Commenti (${this.post().commentCount}:count:)`);

  protected nameOf(user: Post['author']): string {
    return user.displayName ?? $localize`:@@post.deletedUser:Profilo eliminato`;
  }
}
