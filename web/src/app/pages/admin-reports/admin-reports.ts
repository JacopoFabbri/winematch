import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { UiAlert, UiButton, UiCard, UiChip, UiEmptyState, UiPage, UiPageHeader } from '@jacopofabbri/ui-kit';
import { ModerationApi } from '../../core/api/moderation.api';
import { Report, ReportDecision, ReportStatus } from '../../core/api/moderation.models';
import { errorMessageOf } from '../../core/errors/error-messages';
import { LanguageService } from '../../core/i18n/languages';
import { REPORT_REASON_LABELS, REPORT_STATUS_LABELS, REPORT_TARGET_LABELS } from '../../core/i18n/moderation-labels';

const STATUSES: readonly ReportStatus[] = ['Open', 'ActionTaken', 'Dismissed'];

/**
 * Admin: the reports, oldest first. "Rimuovi" deletes the content as its author would (photos, posts, comments,
 * events) and tells them; a profile or a chat cannot be removed. "Sospendi account" closes WineMatch to the author of
 * any reported content; the report stays open until the admin decides on it too.
 */
@Component({
  selector: 'app-admin-reports',
  imports: [RouterLink, UiPage, UiPageHeader, UiCard, UiButton, UiChip, UiAlert, UiEmptyState],
  templateUrl: './admin-reports.html',
  styleUrls: ['../admin-drinks/admin-drinks.scss', './admin-reports.scss'],
})
export class AdminReports implements OnInit {
  private readonly moderation = inject(ModerationApi);
  private readonly dates = new Intl.DateTimeFormat(inject(LanguageService).current, { dateStyle: 'medium', timeStyle: 'short' });

  protected readonly statuses = STATUSES;
  protected readonly status = signal<ReportStatus>('Open');
  protected readonly reports = signal<readonly Report[] | null>(null);
  protected readonly total = signal(0);
  protected readonly page = signal(0);
  protected readonly busy = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly hasMore = computed(() => (this.reports()?.length ?? 0) < this.total());

  async ngOnInit(): Promise<void> {
    await this.load(1);
  }

  protected statusLabel(status: ReportStatus): string {
    return REPORT_STATUS_LABELS[status];
  }

  protected async selectStatus(status: ReportStatus): Promise<void> {
    this.status.set(status);
    this.reports.set(null);
    await this.load(1);
  }

  protected async loadMore(): Promise<void> {
    await this.load(this.page() + 1);
  }

  protected summary(report: Report): string {
    return `${REPORT_TARGET_LABELS[report.targetType]} · ${REPORT_REASON_LABELS[report.reason]}`;
  }

  protected people(report: Report): string {
    const unknown = $localize`:@@adminReports.deleted:profilo eliminato`;
    return $localize`:@@adminReports.people:Segnalato da ${report.reporterName ?? unknown}:reporter: · autore ${report.ownerName ?? unknown}:owner: · ${this.dates.format(new Date(report.createdAt))}:date:`;
  }

  /** The page where the content lives; a chat has none (its messages are in the evidence). */
  protected link(report: Report): readonly string[] | null {
    switch (report.targetType) {
      case 'Profile':
        return ['/profile', report.targetId];
      case 'ProfilePhoto':
        return ['/profile', report.ownerId];
      case 'Post':
        return ['/posts', report.targetId];
      case 'PostComment':
        return report.parentId ? ['/posts', report.parentId] : null;
      case 'Event':
        return ['/events', report.targetId];
      case 'EventComment':
        return report.parentId ? ['/events', report.parentId] : null;
      default:
        return null;
    }
  }

  protected canRemove(report: Report): boolean {
    return report.targetType !== 'Profile' && report.targetType !== 'Chat';
  }

  /** A deleted profile has nothing left to suspend. */
  protected canSuspend(report: Report): boolean {
    return !report.ownerSuspended && report.ownerName !== null;
  }

  protected async setSuspended(report: Report, suspended: boolean): Promise<void> {
    const name = report.ownerName ?? report.ownerId;
    const question = suspended
      ? $localize`:@@adminReports.suspendConfirm:Sospendere l'account di ${name}:name:? Non potrà più usare WineMatch finché non lo riattivi.`
      : $localize`:@@adminReports.reactivateConfirm:Riattivare l'account di ${name}:name:?`;
    if (!confirm(question)) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await (suspended ? this.moderation.suspend(report.ownerId) : this.moderation.reactivate(report.ownerId));
      this.reports.update((list) => (list ?? []).map((r) => (r.ownerId === report.ownerId ? { ...r, ownerSuspended: suspended } : r)));
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  protected async review(report: Report, decision: ReportDecision): Promise<void> {
    if (decision === 'Remove' && !confirm($localize`:@@adminReports.removeConfirm:Eliminare definitivamente il contenuto segnalato?`)) {
      return;
    }
    this.busy.set(true);
    this.error.set(null);
    try {
      await this.moderation.review(report.id, decision);
      this.reports.update((list) => (list ?? []).filter((r) => r.id !== report.id));
      this.total.update((n) => n - 1);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    } finally {
      this.busy.set(false);
    }
  }

  private async load(page: number): Promise<void> {
    try {
      const result = await this.moderation.reports(this.status(), page);
      this.reports.update((list) => (page === 1 ? result.items : [...(list ?? []), ...result.items]));
      this.total.set(result.total);
      this.page.set(page);
    } catch (error) {
      this.error.set(errorMessageOf(error));
    }
  }
}
