import { HttpErrorResponse } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { ResetPassword } from './reset-password';

describe('ResetPassword', () => {
  const userId = '11111111-1111-1111-1111-111111111111';
  const token = 'Q2ZESjhBQkNEXy1lZmc';

  let authService: { resetPassword: ReturnType<typeof vi.fn> };
  let router: Router;

  function create(fragment: string | null): ResetPassword {
    authService = { resetPassword: vi.fn() };

    TestBed.configureTestingModule({
      imports: [ResetPassword],
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: authService },
        { provide: ActivatedRoute, useValue: { snapshot: { fragment } } },
      ],
    });

    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);

    return TestBed.createComponent(ResetPassword).componentInstance;
  }

  function fillForm(component: ResetPassword, newPassword: string, confirmNewPassword: string) {
    component['form'].setValue({ newPassword, confirmNewPassword });
  }

  it('treats a link without the token as incomplete', () => {
    const component = create(`id=${userId}`);
    fillForm(component, 'NewStrongPass1!', 'NewStrongPass1!');

    component['submit']();

    expect(component['linkIncomplete']).toBe(true);
    expect(authService.resetPassword).not.toHaveBeenCalled();
  });

  it('does not submit when the confirmation does not match', () => {
    const component = create(`id=${userId}&token=${token}`);
    fillForm(component, 'NewStrongPass1!', 'Different1!');

    component['submit']();

    expect(authService.resetPassword).not.toHaveBeenCalled();
  });

  it('saves the new password and returns to the login page with a confirmation', () => {
    const component = create(`id=${userId}&token=${token}`);
    authService.resetPassword.mockReturnValue(of(void 0));
    fillForm(component, 'NewStrongPass1!', 'NewStrongPass1!');

    component['submit']();

    expect(authService.resetPassword).toHaveBeenCalledWith(userId, token, 'NewStrongPass1!');
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login', {
      state: { passwordReset: true },
    });
  });

  it('shows the server message when the link has expired', () => {
    const component = create(`id=${userId}&token=${token}`);
    authService.resetPassword.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: {
              errors: {
                'User.InvalidResetToken': [
                  'O link de redefinição é inválido ou expirou. Peça um novo link.',
                ],
              },
            },
          }),
      ),
    );
    fillForm(component, 'NewStrongPass1!', 'NewStrongPass1!');

    component['submit']();

    expect(component['errorMessage']()).toBe(
      'O link de redefinição é inválido ou expirou. Peça um novo link.',
    );
    expect(router.navigateByUrl).not.toHaveBeenCalled();
    expect(component['submitting']()).toBe(false);
  });
});
