import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { TOO_MANY_REQUESTS_MESSAGE } from '../../core/auth/error-utils';
import { ForgotPassword } from './forgot-password';

describe('ForgotPassword', () => {
  let component: ForgotPassword;
  let authService: { forgotPassword: ReturnType<typeof vi.fn> };

  beforeEach(() => {
    authService = { forgotPassword: vi.fn() };

    TestBed.configureTestingModule({
      imports: [ForgotPassword],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    });

    component = TestBed.createComponent(ForgotPassword).componentInstance;
  });

  it('does not submit an invalid email', () => {
    component['form'].setValue({ email: 'maria' });

    component['submit']();

    expect(authService.forgotPassword).not.toHaveBeenCalled();
    expect(component['form'].touched).toBe(true);
  });

  it('confirms the request without saying whether the account exists', () => {
    authService.forgotPassword.mockReturnValue(of(void 0));
    component['form'].setValue({ email: 'maria@example.com' });

    component['submit']();

    expect(authService.forgotPassword).toHaveBeenCalledWith('maria@example.com');
    expect(component['requestedFor']()).toBe('maria@example.com');
    expect(component['submitting']()).toBe(false);
  });

  it('returns to the form to ask for the link again', () => {
    authService.forgotPassword.mockReturnValue(of(void 0));
    component['form'].setValue({ email: 'maria@example.com' });
    component['submit']();

    component['requestAgain']();

    expect(component['requestedFor']()).toBeNull();
    expect(component['form'].getRawValue().email).toBe('maria@example.com');
  });

  it('asks the user to wait when the server limits the attempts', () => {
    authService.forgotPassword.mockReturnValue(
      throwError(() => new HttpErrorResponse({ status: 429 })),
    );
    component['form'].setValue({ email: 'maria@example.com' });

    component['submit']();

    expect(component['errorMessage']()).toBe(TOO_MANY_REQUESTS_MESSAGE);
    expect(component['requestedFor']()).toBeNull();
  });
});
