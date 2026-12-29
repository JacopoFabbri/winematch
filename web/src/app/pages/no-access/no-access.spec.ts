import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AccountApi } from '../../core/api/account.api';
import { AuthService } from '../../core/auth/auth.service';
import { ANONYMOUS_USER } from '../../core/auth/auth.models';
import { NoAccess } from './no-access';

class FakeAccountApi {
  calls: [string | null, boolean][] = [];
  answer: Promise<{ redirectUrl: string }> = new Promise(() => undefined);

  declareAge(birthDate: string | null, adult: boolean): Promise<{ redirectUrl: string }> {
    this.calls.push([birthDate, adult]);
    return this.answer;
  }
}

function settle(): Promise<void> {
  return new Promise((resolve) => setTimeout(resolve));
}

describe('NoAccess', () => {
  let api: FakeAccountApi;

  beforeEach(() => {
    api = new FakeAccountApi();
    TestBed.configureTestingModule({ providers: [provideRouter([]), { provide: AccountApi, useValue: api }] });
    TestBed.inject(AuthService).user.set({ ...ANONYMOUS_USER, authenticated: true, userId: 'u1' });
  });

  it('sends the birth date and the ticked box', async () => {
    const fixture = TestBed.createComponent(NoAccess);
    fixture.detectChanges();
    await fixture.whenStable();
    const element = fixture.nativeElement as HTMLElement;
    const date = element.querySelector('input[type=date]') as HTMLInputElement;
    date.value = '1990-05-04';
    date.dispatchEvent(new Event('input'));
    (element.querySelector('ui-switch button, ui-switch input') as HTMLElement).click();
    fixture.detectChanges();

    (element.querySelector('button[type=submit]') as HTMLButtonElement).click();
    await settle();

    expect(api.calls).toEqual([['1990-05-04', true]]);
  });

  it('shows what is wrong field by field', async () => {
    api.answer = Promise.reject(
      new HttpErrorResponse({
        status: 400,
        error: { code: 'VALIDATION_FAILED', problems: [{ key: 'birthDate', code: 'OUT_OF_RANGE' }, { key: 'adult', code: 'REQUIRED' }] },
      }),
    );
    const fixture = TestBed.createComponent(NoAccess);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    (element.querySelector('button[type=submit]') as HTMLButtonElement).click();
    await settle();
    fixture.detectChanges();

    expect(api.calls).toEqual([[null, false]]);
    expect(element.textContent).toContain('Valore fuori dall');
    expect(element.textContent).toContain('devi dichiarare di essere maggiorenne');
  });

  it('tells a suspended account so, without the 18+ form', () => {
    TestBed.inject(AuthService).user.set({ ...ANONYMOUS_USER, authenticated: true, suspended: true, userId: 'u1' });
    const fixture = TestBed.createComponent(NoAccess);
    fixture.detectChanges();
    const element = fixture.nativeElement as HTMLElement;

    expect(element.textContent).toContain('Account sospeso');
    expect(element.querySelector('input[type=date]')).toBeNull();
    expect(element.textContent).toContain("Elimina l'account");
  });
});
