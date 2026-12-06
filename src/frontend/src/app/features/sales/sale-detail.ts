import { CurrencyPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { Dialog } from 'primeng/dialog';
import { Message } from 'primeng/message';
import { Tag } from 'primeng/tag';
import { Textarea } from 'primeng/textarea';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { PAYMENT_METHOD_LABELS, PaymentMethod, Sale, SalesService } from './sales.service';

const REASON_MAX_LENGTH = 200;

/** A registered sale: /vendas/:id. Administrators can cancel it, which returns its pieces. */
@Component({
  selector: 'app-sale-detail',
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    Dialog,
    Message,
    Tag,
    Textarea,
  ],
  templateUrl: './sale-detail.html',
})
export class SaleDetail {
  private readonly salesService = inject(SalesService);
  private readonly messageService = inject(MessageService);

  private readonly saleId = inject(ActivatedRoute).snapshot.paramMap.get('id')!;
  protected readonly canCancel = inject(AuthService).isAdministrator;
  protected readonly reasonMaxLength = REASON_MAX_LENGTH;

  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly sale = signal<Sale | null>(null);

  protected readonly cancelDialogVisible = signal(false);
  protected readonly cancelling = signal(false);
  protected readonly cancelError = signal<string | null>(null);
  protected readonly reason = new FormControl('', {
    nonNullable: true,
    validators: [
      Validators.required,
      Validators.pattern(/\S/),
      Validators.maxLength(REASON_MAX_LENGTH),
    ],
  });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.salesService.get(this.saleId).subscribe({
      next: (sale) => {
        this.sale.set(sale);
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loadError.set(
          error instanceof HttpErrorResponse && error.status === 404
            ? 'Venda não encontrada.'
            : extractErrorMessage(error, 'Não foi possível carregar a venda.'),
        );
        this.loading.set(false);
      },
    });
  }

  protected paymentLabel(method: PaymentMethod): string {
    return PAYMENT_METHOD_LABELS[method];
  }

  protected openCancel(): void {
    this.reason.reset();
    this.cancelError.set(null);
    this.cancelDialogVisible.set(true);
  }

  protected confirmCancel(): void {
    if (this.reason.invalid) {
      this.reason.markAsTouched();
      return;
    }

    this.cancelling.set(true);
    this.cancelError.set(null);

    this.salesService.cancel(this.saleId, this.reason.value).subscribe({
      next: (sale) => {
        this.cancelling.set(false);
        this.sale.set(sale);
        this.cancelDialogVisible.set(false);
        this.messageService.add({
          severity: 'success',
          summary: `Venda nº ${sale.number} cancelada. As peças voltaram ao estoque.`,
        });
      },
      error: (error: unknown) => {
        this.cancelling.set(false);
        this.cancelError.set(extractErrorMessage(error));
      },
    });
  }
}
