import { TestBed } from '@angular/core/testing';
import { AccountApi } from '../../core/api/account.api';
import { DeleteAccountDialog } from './delete-account-dialog';

class FakeAccountApi {
  deletes = 0;

  delete(): Promise<void> {
    this.deletes++;
    return Promise.reject(new Error('stop before the navigation'));
  }
}

interface DialogInternals {
  typed: { set(value: string): void };
  confirmed(): boolean;
  delete(): Promise<void>;
}

describe('DeleteAccountDialog', () => {
  it('deletes only after the confirmation word is typed', async () => {
    const api = new FakeAccountApi();
    TestBed.configureTestingModule({ providers: [{ provide: AccountApi, useValue: api }] });
    const fixture = TestBed.createComponent(DeleteAccountDialog);
    fixture.componentRef.setInput('open', true);
    fixture.detectChanges();
    const dialog = fixture.componentInstance as unknown as DialogInternals;

    await dialog.delete();
    expect(api.deletes).toBe(0);

    dialog.typed.set('elimina');
    expect(dialog.confirmed()).toBe(true);
    await dialog.delete();
    expect(api.deletes).toBe(1);
  });
});
