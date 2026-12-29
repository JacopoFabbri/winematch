import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { FollowPage } from './social.models';
import { CreateReportRequest, Report, ReportCreated, ReportDecision, ReportPage, ReportStatus } from './moderation.models';

const BLOCKS = '/api/v1/blocks';
const REPORTS = '/api/v1/reports';
const ADMIN_REPORTS = '/api/v1/admin/reports';
const ADMIN_USERS = '/api/v1/admin/users';

/** Blocks, reports, the admins' report queue and account suspensions. */
@Injectable({ providedIn: 'root' })
export class ModerationApi {
  private readonly http = inject(HttpClient);

  blocked(page = 1): Promise<FollowPage> {
    return firstValueFrom(this.http.get<FollowPage>(BLOCKS, { params: { page } }));
  }

  block(userId: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${BLOCKS}/${encodeURIComponent(userId)}`, null));
  }

  unblock(userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(`${BLOCKS}/${encodeURIComponent(userId)}`));
  }

  report(request: CreateReportRequest): Promise<ReportCreated> {
    return firstValueFrom(this.http.post<ReportCreated>(REPORTS, request));
  }

  reports(status: ReportStatus, page = 1): Promise<ReportPage> {
    return firstValueFrom(this.http.get<ReportPage>(ADMIN_REPORTS, { params: { status, page } }));
  }

  review(reportId: string, decision: ReportDecision): Promise<Report> {
    return firstValueFrom(this.http.post<Report>(`${ADMIN_REPORTS}/${reportId}/review`, { decision }));
  }

  /** The account can no longer use WineMatch until it is reactivated. */
  suspend(userId: string): Promise<void> {
    return firstValueFrom(this.http.put<void>(suspensionOf(userId), null));
  }

  reactivate(userId: string): Promise<void> {
    return firstValueFrom(this.http.delete<void>(suspensionOf(userId)));
  }
}

function suspensionOf(userId: string): string {
  return `${ADMIN_USERS}/${encodeURIComponent(userId)}/suspension`;
}
