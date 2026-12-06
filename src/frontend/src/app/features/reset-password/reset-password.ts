import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { LoginNavigationState } from '../../core/auth/models';
import { passwordsMatchValidator, strongPasswordValidator } from '../../core/auth/validators';

interface ResetLink {
  userId: string;
  token: string;
}

// The emailed link carries both values in the fragment, which the browser never sends to a server.
function readResetLink(fragment: string | null): ResetLink | null {
  const params = new URLSearchParams(fragment ?? '');
  const userId = params.get('id');
  const token = params.get('token');

  return userId && token ? { userId, token } : null;
}

@Component({
  selector: 'app-reset-password',
  imports: [ReactiveFormsModule, RouterLink, ButtonDirective, InputText, Message],
  templateUrl: './reset-password.html',
})
export class ResetPassword {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  private readonly link = readResetLink(inject(ActivatedRoute).snapshot.fragment);

  protected readonly linkIncomplete = this.link === null;

  protected readonly form = this.fb.nonNullable.group(
    {
      newPassword: ['', [Validators.required, strongPasswordValidator]],
      confirmNewPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatchValidator('newPassword', 'confirmNewPassword') },
  );

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected isInvalid(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  protected hasMismatch(): boolean {
    return this.form.hasError('passwordsMismatch') && this.form.controls.confirmNewPassword.touched;
  }

  protected submit(): void {
    if (!this.link) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const { newPassword } = this.form.getRawValue();

    this.authService.resetPassword(this.link.userId, this.link.token, newPassword).subscribe({
      next: () => {
        this.submitting.set(false);
        const state: LoginNavigationState = { passwordReset: true };
        this.router.navigateByUrl('/login', { state });
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.errorMessage.set(extractErrorMessage(error));
      },
    });
  }
}
