import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { LoginNavigationState } from '../../core/auth/models';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink, ButtonDirective, InputText, Message],
  templateUrl: './login.html',
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  private readonly navigationState = this.router.currentNavigation()?.extras.state as
    LoginNavigationState | undefined;

  protected readonly passwordChanged = this.navigationState?.passwordChanged === true;
  protected readonly passwordReset = this.navigationState?.passwordReset === true;
  protected readonly sessionExpired = this.navigationState?.sessionExpired === true;

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected isInvalid(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const { email, password } = this.form.getRawValue();

    this.authService.login(email, password).subscribe({
      next: () => {
        this.submitting.set(false);
        this.router.navigateByUrl('/');
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.errorMessage.set(extractErrorMessage(error));
      },
    });
  }
}
