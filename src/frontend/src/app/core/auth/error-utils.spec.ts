import { HttpErrorResponse } from '@angular/common/http';

import {
  DEFAULT_ERROR_MESSAGE,
  extractErrorMessage,
  FORBIDDEN_MESSAGE,
  TOO_MANY_REQUESTS_MESSAGE,
} from './error-utils';

describe('extractErrorMessage', () => {
  it('returns the first message of a ValidationProblem response', () => {
    const error = new HttpErrorResponse({
      status: 400,
      error: { errors: { 'User.InvalidCredentials': ['E-mail ou senha incorretos.'] } },
    });

    expect(extractErrorMessage(error)).toBe('E-mail ou senha incorretos.');
  });

  it('falls back to the default message when the body has no errors', () => {
    const error = new HttpErrorResponse({ status: 500, error: {} });

    expect(extractErrorMessage(error)).toBe(DEFAULT_ERROR_MESSAGE);
  });

  it('uses the given fallback message', () => {
    const error = new HttpErrorResponse({ status: 400, error: {} });

    expect(extractErrorMessage(error, 'Outra mensagem.')).toBe('Outra mensagem.');
  });

  it('explains a rate limit rejection, which has no body', () => {
    const error = new HttpErrorResponse({ status: 429, error: null });

    expect(extractErrorMessage(error)).toBe(TOO_MANY_REQUESTS_MESSAGE);
  });

  it('explains a forbidden response, which has no body', () => {
    const error = new HttpErrorResponse({ status: 403, error: null });

    expect(extractErrorMessage(error)).toBe(FORBIDDEN_MESSAGE);
  });

  it('falls back to the default message for errors that are not HTTP responses', () => {
    expect(extractErrorMessage(new Error('boom'))).toBe(DEFAULT_ERROR_MESSAGE);
  });
});
