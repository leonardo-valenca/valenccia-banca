import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { switchMap } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { StoreService } from './store.service';

@Component({
  selector: 'app-store-settings',
  imports: [ReactiveFormsModule, ButtonDirective, InputNumber, InputText, Message],
  templateUrl: './store-settings.html',
})
export class StoreSettings {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly storeService = inject(StoreService);
  private readonly messageService = inject(MessageService);

  protected readonly form = this.fb.nonNullable.group({
    name: [
      this.authService.currentUser()?.storeName ?? '',
      [Validators.required, Validators.maxLength(100)],
    ],
  });

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  protected readonly maxLowStockThreshold = 999;
  protected readonly thresholdForm = this.fb.group({
    lowStockThreshold: this.fb.control<number | null>(null, [
      Validators.required,
      Validators.min(0),
      Validators.max(this.maxLowStockThreshold),
    ]),
  });
  protected readonly thresholdLoading = signal(true);
  protected readonly thresholdLoadError = signal<string | null>(null);
  protected readonly thresholdSubmitting = signal(false);
  protected readonly thresholdErrorMessage = signal<string | null>(null);

  constructor() {
    this.loadThreshold();
  }

  protected get nameInvalid(): boolean {
    const control = this.form.controls.name;
    return control.invalid && control.touched;
  }

  protected get thresholdInvalid(): boolean {
    const control = this.thresholdForm.controls.lowStockThreshold;
    return control.invalid && control.touched;
  }

  protected loadThreshold(): void {
    this.thresholdLoading.set(true);
    this.thresholdLoadError.set(null);
    this.thresholdForm.disable();

    this.storeService.get().subscribe({
      next: (settings) => {
        this.thresholdForm.reset({ lowStockThreshold: settings.lowStockThreshold });
        this.thresholdForm.enable();
        this.thresholdLoading.set(false);
      },
      error: (error: unknown) => {
        this.thresholdLoadError.set(
          extractErrorMessage(error, 'Não foi possível carregar o limite de estoque baixo.'),
        );
        this.thresholdLoading.set(false);
      },
    });
  }

  protected submitThreshold(): void {
    const threshold = this.thresholdForm.getRawValue().lowStockThreshold;
    if (this.thresholdForm.invalid || threshold === null) {
      this.thresholdForm.markAllAsTouched();
      return;
    }

    this.thresholdSubmitting.set(true);
    this.thresholdErrorMessage.set(null);

    this.storeService.changeLowStockThreshold(threshold).subscribe({
      next: () => {
        this.thresholdSubmitting.set(false);
        this.thresholdForm.markAsPristine();
        this.messageService.add({
          severity: 'success',
          summary: 'Limite de estoque baixo atualizado.',
        });
      },
      error: (error: unknown) => {
        this.thresholdSubmitting.set(false);
        this.thresholdErrorMessage.set(extractErrorMessage(error));
      },
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    // Reloading the session updates the store name shown in the header.
    this.storeService
      .rename(this.form.getRawValue().name)
      .pipe(switchMap(() => this.authService.loadSession()))
      .subscribe({
        next: () => {
          this.submitting.set(false);
          this.form.markAsPristine();
          this.messageService.add({ severity: 'success', summary: 'Nome da loja atualizado.' });
        },
        error: (error: unknown) => {
          this.submitting.set(false);
          this.errorMessage.set(extractErrorMessage(error));
        },
      });
  }
}
