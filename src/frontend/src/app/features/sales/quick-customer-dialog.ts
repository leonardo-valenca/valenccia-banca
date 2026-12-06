import { Component, inject, model, output, signal } from '@angular/core';
import { AbstractControl, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonDirective } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { SelectButton } from 'primeng/selectbutton';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { Customer, CustomersService } from '../customers/customers.service';
import { phoneValidator } from '../customers/phone';

/**
 * Registers a customer without leaving the sale in progress. The preferred channel and the other
 * details stay on the customer's page.
 */
@Component({
  selector: 'app-quick-customer-dialog',
  imports: [ReactiveFormsModule, ButtonDirective, Dialog, InputText, Message, SelectButton],
  templateUrl: './quick-customer-dialog.html',
})
export class QuickCustomerDialog {
  private readonly fb = inject(FormBuilder);
  private readonly customersService = inject(CustomersService);

  readonly visible = model(false);
  readonly created = output<Customer>();

  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly consentOptions = [
    { label: 'Sim', value: true },
    { label: 'Não', value: false },
  ];

  protected readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(100)]],
    phone: ['', [Validators.maxLength(30), phoneValidator]],
    email: ['', [Validators.email, Validators.maxLength(256)]],
    acceptsCommercialContact: [false],
  });

  /** Runs each time the dialog opens. */
  protected prepare(): void {
    this.form.reset();
    this.formError.set(null);
  }

  protected isInvalid(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { name, phone, email, acceptsCommercialContact } = this.form.getRawValue();
    this.saving.set(true);
    this.formError.set(null);

    this.customersService
      .create({
        name,
        phone: phone.trim() || null,
        email: email.trim() || null,
        preferredChannel: null,
        acceptsCommercialContact,
      })
      .subscribe({
        next: (customer) => {
          this.saving.set(false);
          this.created.emit(customer);
          this.visible.set(false);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.formError.set(extractErrorMessage(error));
        },
      });
  }
}
