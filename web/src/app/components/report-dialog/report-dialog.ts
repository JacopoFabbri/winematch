import { Component, inject, input, model, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { UiAlert, UiButton, UiChoice, UiChoiceCards, UiDialog, UiField, UiInput } from '@jacopofabbri/ui-kit';
import { ModerationApi } from '../../core/api/moderation.api';
import { REPORT_REASONS, ReportReason, ReportSubject } from '../../core/api/moderation.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { REPORT_REASON_LABELS } from '../../core/i18n/moderation-labels';

const MAX_NOTE = 1000;

/**
 * Reports a content to the admins: a reason and an optional note. Reporting the same content again while the first
 * report is open changes nothing (the server keeps one).
 */
@Component({
  selector: 'app-report-dialog',
  imports: [FormsModule, UiDialog, UiButton, UiField, UiInput, UiAlert, UiChoiceCards],
  templateUrl: './report-dialog.html',
  styleUrl: '../entry-editor-dialog/entry-editor-dialog.scss',
})
export class ReportDialog {
  private readonly moderation = inject(ModerationApi);

  readonly open = model(false);
  readonly subject = input.required<ReportSubject>();
  readonly reported = output<void>();

  protected readonly maxNote = MAX_NOTE;
  protected readonly reasonOptions: readonly UiChoice[] = REPORT_REASONS.map((r) => ({ id: r, label: REPORT_REASON_LABELS[r] }));
  protected readonly reason = signal<ReportReason | null>(null);
  protected readonly note = signal('');
  protected readonly sending = signal(false);
  protected readonly error = signal<string | null>(null);

  protected setReason(value: string | null): void {
    this.reason.set(REPORT_REASONS.find((r) => r === value) ?? null);
  }

  protected async send(): Promise<void> {
    const reason = this.reason();
    if (!reason) {
      this.error.set($localize`:@@report.reasonRequired:Scegli un motivo.`);
      return;
    }

    this.sending.set(true);
    this.error.set(null);
    try {
      await this.moderation.report({ ...this.subject(), reason, note: this.note().trim() || null });
      this.reason.set(null);
      this.note.set('');
      this.open.set(false);
      this.reported.emit();
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.sending.set(false);
    }
  }
}
