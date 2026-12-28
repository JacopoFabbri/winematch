import { Component, computed, inject, input, linkedSignal, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiButton, UiChip, UiDialog, UiField, UiInput } from '@jacopofabbri/ui-kit';
import { MAX_SCORE, MIN_SCORE, TasteEntry } from '../../core/api/api.models';
import { ProfilesApi } from '../../core/api/profiles.api';
import { errorMessageOf } from '../../core/errors/error-messages';

/**
 * Score and note of a drink of the own card, and its vintages: each vintage has its own score, separate from the
 * drink's one.
 */
@Component({
  selector: 'app-entry-editor-dialog',
  imports: [FormsModule, UiDialog, UiButton, UiField, UiInput, UiAlert, UiChip],
  templateUrl: './entry-editor-dialog.html',
  styleUrl: './entry-editor-dialog.scss',
})
export class EntryEditorDialog {
  private readonly profiles = inject(ProfilesApi);

  readonly open = model(false);
  readonly entry = input.required<TasteEntry>();
  readonly changed = output<TasteEntry>();

  protected readonly minScore = MIN_SCORE;
  protected readonly maxScore = MAX_SCORE;
  protected readonly maxYear = new Date().getFullYear();
  protected readonly title = computed(() => this.entry().drink.name);

  protected readonly score = linkedSignal(() => this.entry().score);
  protected readonly note = linkedSignal(() => this.entry().note ?? '');
  protected readonly vintageYear = signal<number | null>(null);
  protected readonly vintageScore = signal<number | null>(null);
  protected readonly vintageNote = signal('');
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);

  protected removeLabel(year: number): string {
    return $localize`:@@entryEditor.removeVintage:Rimuovi l'annata ${year}:year:`;
  }

  protected async save(): Promise<void> {
    await this.run(() => this.profiles.update(this.entry().drink.id, { score: this.score(), note: this.note() || null }));
  }

  protected async addVintage(): Promise<void> {
    const year = this.vintageYear();
    const score = this.vintageScore();
    if (year === null || score === null) {
      return;
    }
    const saved = await this.run(() =>
      this.profiles.saveVintage(this.entry().drink.id, year, { score, note: this.vintageNote() || null }),
    );
    if (saved) {
      this.vintageYear.set(null);
      this.vintageScore.set(null);
      this.vintageNote.set('');
    }
  }

  protected async removeVintage(year: number): Promise<void> {
    const drinkId = this.entry().drink.id;
    await this.run(async () => {
      await this.profiles.removeVintage(drinkId, year);
      return { ...this.entry(), vintages: this.entry().vintages.filter((v) => v.year !== year) };
    });
  }

  private async run(call: () => Promise<TasteEntry>): Promise<boolean> {
    this.saving.set(true);
    this.error.set(null);
    try {
      this.changed.emit(await call());
      return true;
    } catch (error) {
      this.error.set(errorMessageOf(error));
      return false;
    } finally {
      this.saving.set(false);
    }
  }
}
