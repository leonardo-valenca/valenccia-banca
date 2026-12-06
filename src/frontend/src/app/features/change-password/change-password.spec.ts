import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { ChangePassword } from './change-password';

describe('ChangePassword', () => {
  let component: ChangePassword;
  let authService: { changePassword: ReturnType<typeof vi.fn> };
  let router: Router;

  beforeEach(() => {
    authService = { changePassword: vi.fn() };

    TestBed.configureTestingModule({
      imports: [ChangePassword],
      providers: [provideRouter([]), { provide: AuthService, useValue: authService }],
    });

    component = TestBed.createComponent(ChangePassword).componentInstance;
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  });

  function fillForm(currentPassword: string, newPassword: string, confirmNewPassword: string) {
    component['form'].setValue({ currentPassword, newPassword, confirmNewPassword });
  }

  it('does not submit an empty form', () => {
    fillForm('', '', '');

    component['submit']();

    expect(authService.changePassword).not.toHaveBeenCalled();
  });

  it('does not submit a new password that fails the strength rules', () => {
    fillForm('StrongPass1!', 'weak', 'weak');

    component['submit']();

    expect(authService.changePassword).not.toHaveBeenCalled();
  });

  it('does not submit when the new password equals the current one', () => {
    fillForm('StrongPass1!', 'StrongPass1!', 'StrongPass1!');

    component['submit']();

    expect(authService.changePassword).not.toHaveBeenCalled();
  });

  it('does not submit when the confirmation does not match', () => {
    fillForm('StrongPass1!', 'NewStrongPass1!', 'Different1!');

    component['submit']();

    expect(authService.changePassword).not.toHaveBeenCalled();
  });

  it('changes the password and returns to the login page with a confirmation', () => {
    authService.changePassword.mockReturnValue(of(void 0));
    fillForm('StrongPass1!', 'NewStrongPass1!', 'NewStrongPass1!');

    component['submit']();

    expect(authService.changePassword).toHaveBeenCalledWith('StrongPass1!', 'NewStrongPass1!');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login', {
      state: { passwordChanged: true },
    });
  });

  it('shows the server message when the current password is wrong', () => {
    authService.changePassword.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              errors: { 'User.CurrentPasswordIncorrect': ['A senha atual está incorreta.'] },
            },
          }),
      ),
    );
    fillForm('WrongPass1!', 'NewStrongPass1!', 'NewStrongPass1!');

    component['submit']();

    expect(component['errorMessage']()).toBe('A senha atual está incorreta.');
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });
});
