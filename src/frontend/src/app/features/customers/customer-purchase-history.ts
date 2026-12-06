import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, input, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { Message } from 'primeng/message';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { SaleListItem, SalesService } from '../sales/sales.service';
import { CustomerPurchases } from './customers.service';

/** The sales linked to a customer, newest first, with the totals of those not cancelled. */
@Component({
  selector: 'app-customer-purchase-history',
  imports: [CurrencyPipe, DatePipe, RouterLink, ButtonDirective, Message, TableModule, Tag],
  templateUrl: './customer-purchase-history.html',
})
export class CustomerPurchaseHistory {
  private readonly salesService = inject(SalesService);

  readonly customerId = input.required<string>();
  readonly summary = input.required<CustomerPurchases>();

  protected readonly pageSize = 10;

  protected readonly sales = signal<SaleListItem[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  /** Called by the table on its first render and on every page change. */
  protected onPage(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.salesService
      .search({
        search: '',
        customerId: this.customerId(),
        from: null,
        to: null,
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
          this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar as compras.'));
          this.loading.set(false);
        },
      });
  }
}
