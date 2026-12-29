import { HttpErrorResponse } from '@angular/common/http';
import { errorMessage, errorMessageOf, fieldErrorsOf } from './error-messages';

describe('error messages', () => {
  it('translates a known code', () => {
    expect(errorMessage('LOGIN_FAILED')).toBe('Accesso non riuscito. Riprova.');
    expect(errorMessage('LOGIN_UNAVAILABLE')).toBe('Il servizio di accesso non risponde. Riprova tra qualche istante.');
  });

  it('falls back to the generic message for unknown or missing codes', () => {
    expect(errorMessage('SOMETHING_NEW')).toBe(errorMessage('INTERNAL_ERROR'));
    expect(errorMessage(null)).toBe(errorMessage('INTERNAL_ERROR'));
  });

  it('reads the code of a ProblemDetails', () => {
    const error = new HttpErrorResponse({ status: 403, error: { code: 'ACCOUNT_NO_ACCESS' } });

    expect(errorMessageOf(error)).toBe(errorMessage('ACCOUNT_NO_ACCESS'));
  });

  it('reports a network failure as an unreachable service', () => {
    expect(errorMessageOf(new HttpErrorResponse({ status: 0 }))).toBe(errorMessage('SERVICE_UNAVAILABLE'));
  });

  it('maps the problems of a validation error to field texts', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { code: 'VALIDATION_FAILED', problems: [{ key: 'birthDate', code: 'OUT_OF_RANGE' }, { key: 'bio', code: 'NEW_CODE' }] },
    });

    const fields = fieldErrorsOf(error);

    expect(fields['birthDate']).toBe("Valore fuori dall'intervallo consentito.");
    expect(fields['bio']).toBe('Valore non valido.');
  });

  it('has no field texts for an error without problems', () => {
    expect(fieldErrorsOf(new HttpErrorResponse({ status: 404, error: { code: 'DRINK_NOT_FOUND' } }))).toEqual({});
  });
});
