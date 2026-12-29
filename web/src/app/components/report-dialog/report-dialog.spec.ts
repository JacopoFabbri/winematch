import { TestBed } from '@angular/core/testing';
import { ModerationApi } from '../../core/api/moderation.api';
import { CreateReportRequest, ReportCreated } from '../../core/api/moderation.models';
import { ReportDialog } from './report-dialog';

class FakeModerationApi {
  sent: CreateReportRequest[] = [];

  report(request: CreateReportRequest): Promise<ReportCreated> {
    this.sent.push(request);
    return Promise.resolve({ id: 'r1', status: 'Open' });
  }
}

interface DialogInternals {
  setReason(value: string | null): void;
  note: { set(value: string): void };
  error(): string | null;
  send(): Promise<void>;
}

describe('ReportDialog', () => {
  it('asks for a reason, then sends the subject with reason and note and closes', async () => {
    const api = new FakeModerationApi();
    TestBed.configureTestingModule({ providers: [{ provide: ModerationApi, useValue: api }] });
    const fixture = TestBed.createComponent(ReportDialog);
    fixture.componentRef.setInput('subject', { targetType: 'Post', targetId: 'p1', ownerId: 'u2', excerpt: 'Testo' });
    fixture.componentRef.setInput('open', true);
    let reported = 0;
    fixture.componentInstance.reported.subscribe(() => reported++);
    fixture.detectChanges();
    const dialog = fixture.componentInstance as unknown as DialogInternals;

    await dialog.send();
    expect(dialog.error()).toBe('Scegli un motivo.');
    expect(api.sent.length).toBe(0);

    dialog.setReason('Spam');
    dialog.note.set('  pubblicità  ');
    await dialog.send();

    expect(api.sent).toEqual([{ targetType: 'Post', targetId: 'p1', ownerId: 'u2', excerpt: 'Testo', reason: 'Spam', note: 'pubblicità' }]);
    expect(fixture.componentInstance.open()).toBe(false);
    expect(reported).toBe(1);
  });
});
