import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { DEFAULT_ERROR_MESSAGE } from '../../core/auth/error-utils';
import { Login } from './login';

describe('Login', () => {
  let component: Login;
  let authService: { login: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    authService = { login: vi.fn() };

    TestBed.configureTestingModule({
      imports: [Login],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    });

    component = TestBed.createComponent(Login).componentInstance;
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  function fillForm(email: string, password: string) {
    component['form'].setValue({ email, password });
  }

  it('does not submit an invalid form and marks the fields as touched', () => {
    fillForm('', '');

    component['submit']();

    expect(authService.login).not.toHaveBeenCalled();
    expect(component['form'].touched).toBe(true);
  });

  it('navigates to the home page after logging in', () => {
    authService.login.mockReturnValue(of({ id: '1', email: 'user@example.com' }));
    fillForm('user@example.com', 'StrongPass1!');

    component['submit']();

    expect(authService.login).toHaveBeenCalledWith('user@example.com', 'StrongPass1!');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/');
    expect(component['submitting']()).toBe(false);
  });

  it('shows the message returned by the server when the login is rejected', () => {
    authService.login.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { errors: { 'User.InvalidCredentials': ['E-mail ou senha incorretos.'] } },
          }),
      ),
    );
    fillForm('user@example.com', 'WrongPass1!');

    component['submit']();

    expect(component['errorMessage']()).toBe('E-mail ou senha incorretos.');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
    expect(component['submitting']()).toBe(false);
  });

  it('shows a generic message when the server cannot be reached', () => {
    authService.login.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 0 })));
    fillForm('user@example.com', 'StrongPass1!');

    component['submit']();

    expect(component['errorMessage']()).toBe(DEFAULT_ERROR_MESSAGE);
  });
});
