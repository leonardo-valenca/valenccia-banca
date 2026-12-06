import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { debounceTime, distinctUntilChanged, merge } from 'rxjs';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { PAYMENT_METHOD_LABELS, PaymentMethod, SaleListItem, SalesService } from './sales.service';

function nextDay(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1);
}

/** The sales of the store, newest first. */
@Component({
  selector: 'app-sales',
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    DatePicker,
    InputText,
    Message,
    TableModule,
    Tag,
  ],
  templateUrl: './sales.html',
})
export class Sales {
  private readonly salesService = inject(SalesService);

  protected readonly pageSize = 20;

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly from = new FormControl<Date | null>(null);
  protected readonly to = new FormControl<Date | null>(null);

  protected readonly sales = signal<SaleListItem[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly periodError = signal<string | null>(null);

  constructor() {
    // A new filter starts again from the first page.
    merge(
      this.search.valueChanges.pipe(debounceTime(300), distinctUntilChanged()),
      this.from.valueChanges,
      this.to.valueChanges,
    )
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.first.set(0);
        this.load();
      });
  }

  protected paymentLabel(method: PaymentMethod): string {
    return PAYMENT_METHOD_LABELS[method];
  }

  /** Called by the table on its first render and on every page change. */
  protected onPage(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected load(): void {
    const from = this.from.value;
    const to = this.to.value;

    if (from && to && from > to) {
      this.periodError.set('A data final deve ser igual ou posterior à inicial.');
      return;
    }
    this.periodError.set(null);
    this.loading.set(true);
    this.loadError.set(null);

    this.salesService
      .search({
        search: this.search.value,
        customerId: null,
        from,
        // The last day counts whole, so the period ends at the start of the next one.
        to: to ? nextDay(to) : null,
        page: Math.floor(this.first() / this.pageSize) + 1,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: (result) => {
          this.sales.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar as vendas.'));
          this.loading.set(false);
        },
      });
  }
}
