import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiEmptyState, UiPage, UiPageHeader, UiSkeleton } from '@jacopofabbri/ui-kit';
import { AddDrinkDialog } from '../../components/add-drink-dialog/add-drink-dialog';
import { EntryEditorDialog } from '../../components/entry-editor-dialog/entry-editor-dialog';
import { TasteEntryItem } from '../../components/taste-entry-item/taste-entry-item';
import { DRINK_CATEGORIES, DrinkCategory, Profile as ProfileModel, TasteEntry } from '../../core/api/api.models';
import { PoolApi } from '../../core/api/pool.api';
import { ProfilesApi } from '../../core/api/profiles.api';
import { ChatStarter } from '../../core/chat/chat-starter';
import { errorMessageOf } from '../../core/errors/error-messages';
import { CATEGORY_LABELS, GENDER_LABELS } from '../../core/i18n/drink-labels';

const ME = 'me';

/**
 * A profile with its taste card: one ranking per category, paginated. The owner adds, edits, removes and moves the
 * drinks of the ranking; the others only read.
 */
@Component({
  selector: 'app-profile',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiAlert, UiEmptyState, UiSkeleton, TasteEntryItem, AddDrinkDialog, EntryEditorDialog],
  templateUrl: './profile.html',
  styleUrl: './profile.scss',
})
export class Profile {
  private readonly profiles = inject(ProfilesApi);
  private readonly pool = inject(PoolApi);
  private readonly chats = inject(ChatStarter);
  private readonly router = inject(Router);

  /** Route parameter; the home page shows the own profile. */
  readonly userId = input<string>(ME);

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

  protected async remove(entry: TasteEntry): Promise<void> {
    await this.mutate(() => this.profiles.remove(entry.drink.id));
  }

  private async load(userId: string): Promise<void> {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.profile.set(await this.profiles.get(userId));
      await this.reloadCard(1);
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
