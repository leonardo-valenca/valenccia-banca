import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { SelectButton } from 'primeng/selectbutton';
import { Tag } from 'primeng/tag';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import {
  CONTACT_CHANNEL_LABELS,
  ContactChannel,
  Customer,
  CustomerFields,
  CustomersService,
} from './customers.service';
import { CustomerPurchaseHistory } from './customer-purchase-history';
import { formatPhone, phoneValidator } from './phone';

/** The preferred channel needs the contact it uses: a phone for WhatsApp and calls, an address for email. */
function channelHasContact(group: AbstractControl): ValidationErrors | null {
  const { phone, email, preferredChannel } = group.value as {
    phone: string | null;
    email: string | null;
    preferredChannel: ContactChannel | null;
  };
  const missing =
    preferredChannel === 'Email' ? !email?.trim() : preferredChannel !== null && !phone?.trim();
  return missing ? { channelWithoutContact: true } : null;
}

/** Registers a customer or edits one: /clientes/novo or /clientes/:id. */
@Component({
  selector: 'app-customer-form',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    InputText,
    Message,
    Select,
    SelectButton,
    Tag,
    CustomerPurchaseHistory,
  ],
  templateUrl: './customer-form.html',
})
export class CustomerForm {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly customersService = inject(CustomersService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);

  private readonly customerId = inject(ActivatedRoute).snapshot.paramMap.get('id');
  protected readonly isNew = this.customerId === null;

  /** Erasing a customer's data cannot be undone, so only administrators can do it. */
  protected readonly canErase = inject(AuthService).isAdministrator;

  protected readonly loading = signal(!this.isNew);
  protected readonly loadError = signal<string | null>(null);
  protected readonly customer = signal<Customer | null>(null);
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  protected readonly channelOptions = (Object.keys(CONTACT_CHANNEL_LABELS) as ContactChannel[]).map(
    (channel) => ({ label: CONTACT_CHANNEL_LABELS[channel], value: channel }),
  );

  protected readonly consentOptions = [
    { label: 'Sim', value: true },
    { label: 'Não', value: false },
  ];

  protected readonly form = this.fb.group(
    {
      name: ['', [Validators.required, Validators.maxLength(100)]],
      phone: ['', [Validators.maxLength(30), phoneValidator]],
      email: ['', [Validators.email, Validators.maxLength(256)]],
      preferredChannel: [null as ContactChannel | null],
      acceptsCommercialContact: [false],
    },
    { validators: channelHasContact },
  );

  constructor() {
    if (this.customerId) {
      this.load();
    }
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.customersService.get(this.customerId!).subscribe({
      next: (customer) => {
        this.showCustomer(customer);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(
          error instanceof HttpErrorResponse && error.status === 404
            ? 'Cliente não encontrado.'
            : extractErrorMessage(error, 'Não foi possível carregar o cliente.'),
        );
        this.loading.set(false);
      },
    });
  }

  protected isInvalid(control: AbstractControl): boolean {
    return control.invalid && control.touched;
  }

  protected get channelInvalid(): boolean {
    return (
      this.form.hasError('channelWithoutContact') && this.form.controls.preferredChannel.touched
    );
  }

  protected save(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.formError.set(null);

    const request = this.customerId
      ? this.customersService.update(this.customerId, this.fields())
      : this.customersService.create(this.fields());

    request.subscribe({
      next: (customer) => {
        this.saving.set(false);
        if (this.isNew) {
          this.messageService.add({ severity: 'success', summary: 'Cliente cadastrado.' });
          this.router.navigate(['/clientes', customer.id]);
          return;
        }

        this.showCustomer(customer);
        this.messageService.add({ severity: 'success', summary: 'Alterações salvas.' });
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.formError.set(extractErrorMessage(error));
      },
    });
  }

  protected confirmStatus(customer: Customer): void {
    if (!customer.isActive) {
      this.changeStatus(customer, true);
      return;
    }

    this.confirmationService.confirm({
      header: 'Inativar cliente',
      message: `${customer.name} deixa de ser oferecido ao registrar uma venda, mas continua no histórico. O cadastro pode ser ativado de novo depois.`,
      acceptLabel: 'Inativar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () => this.changeStatus(customer, false),
    });
  }

  protected confirmAnonymize(customer: Customer): void {
    this.confirmationService.confirm({
      header: 'Anonimizar cliente',
      message: `O nome, o telefone e o e-mail de ${customer.name} serão apagados e a autorização de contato será retirada. As compras continuam no histórico da loja, sem identificar a pessoa. Esta ação não pode ser desfeita.`,
      acceptLabel: 'Anonimizar',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () =>
        this.customersService.anonymize(customer.id).subscribe({
          next: () => {
            this.messageService.add({ severity: 'success', summary: 'Cliente anonimizado.' });
            this.load();
          },
          error: (error: unknown) => this.showError(error),
        }),
    });
  }

  protected confirmDelete(customer: Customer): void {
    this.confirmationService.confirm({
      header: 'Excluir cliente',
      message: `O cadastro de ${customer.name} será excluído. Esta ação não pode ser desfeita.`,
      acceptLabel: 'Excluir',
      rejectLabel: 'Cancelar',
      acceptButtonProps: { severity: 'danger' },
      rejectButtonProps: { severity: 'secondary', outlined: true },
      accept: () =>
        this.customersService.delete(customer.id).subscribe({
          next: () => {
            this.messageService.add({ severity: 'success', summary: 'Cliente excluído.' });
            this.router.navigateByUrl('/clientes');
          },
          error: (error: unknown) => this.showError(error),
        }),
    });
  }

  private showCustomer(customer: Customer): void {
    this.customer.set(customer);
    this.form.reset({
      name: customer.name,
      phone: formatPhone(customer.phone),
      email: customer.email ?? '',
      preferredChannel: customer.preferredChannel,
      acceptsCommercialContact: customer.acceptsCommercialContact,
    });

    if (customer.isAnonymized) {
      this.form.disable();
    }
  }

  private fields(): CustomerFields {
    const { name, phone, email, preferredChannel, acceptsCommercialContact } =
      this.form.getRawValue();
    return {
      name: name ?? '',
      phone: phone?.trim() || null,
      email: email?.trim() || null,
      preferredChannel: preferredChannel ?? null,
      acceptsCommercialContact: acceptsCommercialContact ?? false,
    };
  }

  private changeStatus(customer: Customer, isActive: boolean): void {
    this.customersService.setActive(customer.id, isActive).subscribe({
      next: () => {
        this.customer.update((current) => (current ? { ...current, isActive } : current));
        this.messageService.add({
          severity: 'success',
          summary: `Cliente ${isActive ? 'ativado' : 'inativado'}.`,
        });
      },
      error: (error: unknown) => this.showError(error),
    });
  }

  private showError(error: unknown): void {
    this.messageService.add({ severity: 'error', summary: extractErrorMessage(error) });
  }
}
