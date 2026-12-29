import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { ModerationApi } from '../../core/api/moderation.api';
import { Report, ReportDecision, ReportPage, ReportTarget } from '../../core/api/moderation.models';
import { AdminReports } from './admin-reports';

function report(id: string, targetType: ReportTarget, parentId: string | null = null): Report {
  return {
    id,
    reporterId: 'u1',
    reporterName: 'Anna',
    targetType,
    targetId: 't-' + id,
    parentId,
    ownerId: 'u2',
    ownerName: null,
    reason: 'Spam',
    note: 'Nota ' + id,
    excerpt: null,
    evidence: targetType === 'Chat' ? '[2026-12-01] u2: ciao' : null,
    status: 'Open',
    createdAt: '2026-12-01T10:00:00Z',
    reviewedAt: null,
  };
}

class FakeModerationApi {
  reviewed: [string, ReportDecision][] = [];

  reports(): Promise<ReportPage> {
    return Promise.resolve({ items: [report('a', 'PostComment', 'post-1'), report('b', 'Chat')], page: 1, pageSize: 20, total: 2 });
  }

  review(reportId: string, decision: ReportDecision): Promise<Report> {
    this.reviewed.push([reportId, decision]);
    return Promise.resolve(report(reportId, 'Post'));
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('AdminReports', () => {
  it('links the content, shows the chat evidence, offers removal only where possible and reviews', async () => {
    const api = new FakeModerationApi();
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: ModerationApi, useValue: api }] });
    const fixture = TestBed.createComponent(AdminReports);
    fixture.detectChanges();
    await settle();
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.querySelector('a[href="/posts/post-1"]')).not.toBeNull();
    expect(element.textContent).toContain('u2: ciao');
    expect(element.textContent).toContain('profilo eliminato');
    const removes = [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Rimuovi il contenuto');
    expect(removes.length).toBe(1);

    [...element.querySelectorAll('button')].filter((b) => b.textContent?.trim() === 'Archivia')[1].click();
    await settle();
    fixture.detectChanges();

    expect(api.reviewed).toEqual([['b', 'Dismiss']]);
    expect(element.textContent).not.toContain('u2: ciao');
  });
});
