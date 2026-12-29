import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import {
  UiAlert,
  UiAvatar,
  UiButton,
  UiCard,
  UiEmptyState,
  UiFileRejection,
  UiImagePicker,
  UiImageTile,
  UiPage,
  UiPageHeader,
  UiSkeleton,
  UiSortableHandle,
  UiSortableItem,
  UiSortableList,
  UiSortableMove,
} from '@jacopofabbri/ui-kit';
import { AddDrinkDialog } from '../../components/add-drink-dialog/add-drink-dialog';
import { EntryEditorDialog } from '../../components/entry-editor-dialog/entry-editor-dialog';
import { EventCard } from '../../components/event-card/event-card';
import { ReportDialog } from '../../components/report-dialog/report-dialog';
import { ModerationApi } from '../../core/api/moderation.api';
import { ReportSubject } from '../../core/api/moderation.models';
import { PostCard } from '../../components/post-card/post-card';
import { TasteEntryItem } from '../../components/taste-entry-item/taste-entry-item';
import { DRINK_CATEGORIES, DrinkCategory, Profile as ProfileModel, TasteEntry } from '../../core/api/api.models';
import { EventsApi } from '../../core/api/events.api';
import { WineEvent } from '../../core/api/events.models';
import { PoolApi } from '../../core/api/pool.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { SocialApi } from '../../core/api/social.api';
import { MAX_PHOTO_BYTES, MAX_PROFILE_PHOTOS, PHOTO_TYPES, Post, PostCursor, ProfilePhoto } from '../../core/api/social.models';
import { PostLikes } from '../../core/social/post-likes';
import { ChatStarter } from '../../core/chat/chat-starter';
import { errorMessage, errorMessageOf } from '../../core/errors/error-messages';
import { CATEGORY_LABELS, GENDER_LABELS } from '../../core/i18n/drink-labels';

const ME = 'me';

function toUserId(value: string | undefined): string {
  return value || ME;
}

/**
 * A profile with its taste card: one ranking per category, paginated. The owner adds, edits, removes and moves the
 * drinks of the ranking; the others only read. Personal photos and posts are shown only to the owner and to accepted
 * followers; the others see the counts and a follow button (the owner accepts the request).
 */
@Component({
  selector: 'app-profile',
  imports: [
    RouterLink,
    UiPage,
    UiPageHeader,
    UiCard,
    UiButton,
    UiAlert,
    UiAvatar,
    UiEmptyState,
    UiImagePicker,
    UiImageTile,
    UiSkeleton,
    UiSortableList,
    UiSortableItem,
    UiSortableHandle,
    TasteEntryItem,
    AddDrinkDialog,
    EntryEditorDialog,
    PostCard,
    EventCard,
    ReportDialog,
  ],
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
})
export class Profile {
  private readonly profiles = inject(ProfilesApi);
  private readonly pool = inject(PoolApi);
  private readonly chats = inject(ChatStarter);
  private readonly router = inject(Router);
  private readonly social = inject(SocialApi);
  private readonly postLikes = inject(PostLikes);
  private readonly eventsApi = inject(EventsApi);
  private readonly moderation = inject(ModerationApi);

  /**
   * Route parameter; the home page shows the own profile. With withComponentInputBinding the router sets an input
   * whose parameter is missing to undefined (not to its default), so the home route would ask for "undefined".
   */
  readonly userId = input(ME, { transform: toUserId });

  protected readonly categories = DRINK_CATEGORIES;
  protected readonly profile = signal<ProfileModel | null>(null);
  protected readonly category = signal<DrinkCategory>('Wine');
  protected readonly entries = signal<readonly TasteEntry[]>([]);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly adding = signal(false);
  protected readonly editing = signal<TasteEntry | null>(null);
  protected readonly editorOpen = signal(false);
  protected readonly posts = signal<readonly Post[]>([]);
  protected readonly postsNext = signal<PostCursor | null>(null);
  /** The events of the profile the viewer may see: the public ones, and the private ones they are invited to. */
  protected readonly events = signal<readonly WineEvent[]>([]);
  protected readonly eventsTotal = signal(0);
  protected readonly eventsPage = signal(0);
  protected readonly postBusy = signal<string | null>(null);
  protected readonly notice = signal<string | null>(null);
  protected readonly reportOpen = signal(false);
  protected readonly reportSubject = signal<ReportSubject | null>(null);
  protected readonly maxPhotos = MAX_PROFILE_PHOTOS;
  protected readonly maxPhotoBytes = MAX_PHOTO_BYTES;
  protected readonly photoTypes = PHOTO_TYPES;

  /** Owner or accepted follower: sees personal photos and posts. */
  protected readonly canSeePrivate = computed(() => {
    const p = this.profile();
    return !!p && (p.isMe || !!p.relation?.canSeePrivate);
  });
  protected readonly photos = computed(() => this.profile()?.photos ?? []);
  protected readonly canAddPhoto = computed(() => this.isMe() && this.photos().length < MAX_PROFILE_PHOTOS);
  protected readonly followState = computed(() => this.profile()?.relation?.outgoing ?? 'None');
  protected readonly countsText = computed(() => {
    const counts = this.profile()?.follows;
    return counts ? $localize`:@@profile.counts:${counts.followers}:followers: follower · ${counts.following}:following: seguiti` : '';
  });
  protected readonly requestsLabel = computed(() => $localize`:@@profile.requests:Richieste (${this.profile()?.follows?.requests ?? 0}:count:)`);

  protected readonly isMe = computed(() => this.profile()?.isMe ?? false);
  protected readonly hasMore = computed(() => this.entries().length < this.total());
  protected readonly subtitle = computed(() => {
    const p = this.profile();
    if (!p) {
      return '';
    }
    const parts = [$localize`:@@profile.age:${p.age}:age: anni`, `${p.city.name}, ${p.city.countryCode}`];
    if (p.gender) {
      parts.push(GENDER_LABELS[p.gender]);
    }
    return parts.join(' · ');
  });
  protected readonly emptyMessage = computed(() =>
    this.isMe()
      ? $localize`:@@profile.emptyMine:La classifica è vuota: aggiungi la prima bevanda.`
      : $localize`:@@profile.emptyOther:Nessuna bevanda in questa classifica.`,
  );

  constructor() {
    effect(() => {
      void this.load(this.userId());
    });
  }

  /** Follow, withdraw a pending request, or stop following. */
  protected async toggleFollow(): Promise<void> {
    const p = this.profile();
    if (!p || p.isMe) {
      return;
    }
    await this.mutateProfile(async () => {
      if (this.followState() === 'None') {
        await this.social.follow(p.userId);
      } else {
        await this.social.unfollow(p.userId);
      }
    });
  }

  /** Reports the profile itself (name, bio) or one of its photos. */
  protected reportProfile(photo?: ProfilePhoto): void {
    const p = this.profile();
    if (!p) {
      return;
    }
    this.reportSubject.set(
      photo
        ? { targetType: 'ProfilePhoto', targetId: photo.id, ownerId: p.userId }
        : { targetType: 'Profile', targetId: p.userId, ownerId: p.userId, excerpt: [p.displayName, p.bio].filter(Boolean).join('\n') },
    );
    this.reportOpen.set(true);
  }

  protected onReported(): void {
    this.notice.set($localize`:@@report.sent:Segnalazione inviata: la vedranno i moderatori.`);
  }

  /** After a block the profile disappears for both: back to the home. */
  protected async block(): Promise<void> {
    const p = this.profile();
    const question = $localize`:@@profile.blockConfirm:Bloccare ${p?.displayName}:name:? Non vi vedrete più nella pool, nelle chat e nei profili, e i follow tra voi vengono tolti.`;
    if (!p || p.isMe || !confirm(question)) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.moderation.block(p.userId);
      await this.router.navigate(['/blocked']);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  /** The link to share with friends: the profile page of this user. */
  protected async share(): Promise<void> {
    const p = this.profile();
    if (!p) {
      return;
    }
    // Without the language prefix: the server opens it in the language of whoever receives the link.
    const url = new URL(this.router.serializeUrl(this.router.createUrlTree(['/profile', p.userId])), document.location.origin).href;
    try {
      await navigator.clipboard.writeText(url);
      this.notice.set($localize`:@@profile.linkCopied:Link copiato: mandalo ai tuoi amici.`);
    } catch {
      this.notice.set(url);
    }
  }

  protected async uploadPhoto(file: File): Promise<void> {
    await this.mutateProfile(() => this.social.uploadPhoto(file));
  }

  protected photoRejected(rejection: UiFileRejection): void {
    this.error.set(errorMessage(rejection.reason === 'size' ? 'PHOTO_TOO_LARGE' : 'PHOTO_INVALID'));
  }

  protected async deletePhoto(photo: ProfilePhoto): Promise<void> {
    await this.mutateProfile(() => this.social.deletePhoto(photo.id));
  }

  protected async makePrimary(photo: ProfilePhoto): Promise<void> {
    await this.mutateProfile(() => this.social.makePrimary(photo.id));
  }

  protected photoAlt(photo: ProfilePhoto): string {
    return $localize`:@@profile.photoAlt:Foto ${photo.position}:position: di ${this.profile()?.displayName ?? ''}:name:`;
  }

  protected async loadMorePosts(): Promise<void> {
    await this.fetchPosts(this.postsNext());
  }

  protected async togglePostLike(post: Post): Promise<void> {
    this.postBusy.set(post.id);
    this.error.set(null);
    try {
      const updated = await this.postLikes.toggle(post);
      this.posts.update((list) => list.map((p) => (p.id === updated.id ? updated : p)));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.postBusy.set(null);
    }
  }

  protected categoryLabel(category: DrinkCategory): string {
    const card = this.profile()?.card;
    const count = card ? card[this.summaryKey(category)] : 0;
    return `${CATEGORY_LABELS[category]} (${count})`;
  }

  protected moveUpLabel(entry: TasteEntry): string {
    return $localize`:@@profile.moveUp:Sposta su ${entry.drink.name}:name:`;
  }

  protected moveDownLabel(entry: TasteEntry): string {
    return $localize`:@@profile.moveDown:Sposta giù ${entry.drink.name}:name:`;
  }

  /** A like to the taste card of another user; pressed again, it is taken back. */
  protected async toggleLike(): Promise<void> {
    const p = this.profile();
    if (!p || p.isMe) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await (p.likedByMe ? this.pool.unlike(p.userId) : this.pool.like(p.userId));
      this.profile.set({ ...p, likedByMe: !p.likedByMe });
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected async selectCategory(category: DrinkCategory): Promise<void> {
    this.category.set(category);
    await this.reloadCard(1);
  }

  protected async loadMore(): Promise<void> {
    await this.fetchPage(this.page() + 1);
  }

  protected edit(entry: TasteEntry): void {
    this.editing.set(entry);
    this.editorOpen.set(true);
  }

  protected async onAdded(): Promise<void> {
    await this.refresh();
  }

  protected onChanged(entry: TasteEntry): void {
    this.editing.set(entry);
    this.entries.update((list) => list.map((e) => (e.drink.id === entry.drink.id ? entry : e)));
  }

  protected async move(entry: TasteEntry, delta: number): Promise<void> {
    await this.mutate(() => this.profiles.move(entry.drink.id, entry.position + delta));
  }

  /**
   * A drag in the ranking: the list shows the new order at once, the server places the drink at the position of the
   * entry it landed on (positions are absolute, so this works with only some pages loaded).
   */
  protected async dropped(move: UiSortableMove): Promise<void> {
    const list = [...this.entries()];
    const entry = list[move.from];
    const target = list[move.to];
    if (!entry || !target) {
      return;
    }
    list.splice(move.from, 1);
    list.splice(move.to, 0, entry);
    this.entries.set(list);
    await this.mutate(() => this.profiles.move(entry.drink.id, target.position));
    if (this.error()) {
      // Refused: back to the order the server has.
      await this.refresh().catch(() => undefined);
    }
  }

  protected async remove(entry: TasteEntry): Promise<void> {
    await this.mutate(() => this.profiles.remove(entry.drink.id));
  }

  private async load(userId: string): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.profile.set(await this.profiles.get(userId));
      this.notice.set(null);
      await this.reloadCard(1);
      await this.reloadPosts();
      await this.fetchEvents(1);
    } catch (error) {
      if (userId === ME && error instanceof HttpErrorResponse && error.error?.code === 'PROFILE_NOT_FOUND') {
        await this.router.navigateByUrl('/profile/edit');
        return;
      }
      this.error.set(errorMessageOf(error));
    } finally {
      this.loading.set(false);
    }
  }

  /** A change of follows or photos: the profile is read again (relation, counts, photos, avatar, posts). */
  private async mutateProfile(call: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    this.notice.set(null);
    try {
      await call();
      this.profile.set(await this.profiles.get(this.userId()));
      await this.reloadPosts();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected async loadMoreEvents(): Promise<void> {
    await this.fetchEvents(this.eventsPage() + 1);
  }

  private async fetchEvents(page: number): Promise<void> {
    const p = this.profile();
    if (!p) {
      return;
    }
    try {
      const result = await this.eventsApi.byProfile(p.userId, page);
      this.events.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
      this.eventsTotal.set(result.total);
      this.eventsPage.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  private async reloadPosts(): Promise<void> {
    this.posts.set([]);
    this.postsNext.set(null);
    if (this.canSeePrivate()) {
      await this.fetchPosts(null);
    }
  }

  private async fetchPosts(before: PostCursor | null): Promise<void> {
    const p = this.profile();
    if (!p) {
      return;
    }
    try {
      const page = await this.social.posts(p.userId, before);
      this.posts.update((list) => (before ? [...list, ...page.items] : page.items));
      this.postsNext.set(page.next);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }

  private async mutate(call: () => Promise<unknown>): Promise<void> {
    this.busy.set(true);
    this.error.set(null);
    try {
      await call();
      await this.refresh();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  /** Counts and every page already shown: a move or a removal changes the positions of the others. */
  private async refresh(): Promise<void> {
    this.profile.set(await this.profiles.get(this.userId()));
    await this.reloadCard(Math.max(1, this.page()));
  }

  private async reloadCard(pages: number): Promise<void> {
    this.entries.set([]);
    this.total.set(0);
    this.page.set(0);
    for (let page = 1; page <= pages; page++) {
      await this.fetchPage(page);
      if (!this.hasMore()) {
        break;
      }
    }
  }

  private async fetchPage(page: number): Promise<void> {
    const result = await this.profiles.card(this.userId(), this.category(), page);
    this.entries.update((list) => (page === 1 ? result.items : [...list, ...result.items]));
    this.total.set(result.total);
    this.page.set(page);
  }

  private summaryKey(category: DrinkCategory): 'wine' | 'beer' | 'amaro' {
    return category === 'Wine' ? 'wine' : category === 'Beer' ? 'beer' : 'amaro';
  }

  /** Opens the chat with this person (a new temporary one if there is none). */
  protected async write(userId: string): Promise<void> {
    this.error.set(null);
    try {
      await this.chats.open(userId);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
