import { CurrencyPipe, DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { Checkbox } from 'primeng/checkbox';
import { InputNumber } from 'primeng/inputnumber';
import { Message } from 'primeng/message';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { debounceTime, distinctUntilChanged, merge } from 'rxjs';

import { extractErrorMessage } from '../../core/auth/error-utils';
import {
  CONTACT_CHANNEL_LABELS,
  ContactChannel,
  CustomersService,
  InactiveCustomer,
} from './customers.service';
import { formatPhone } from './phone';

const DEFAULT_DAYS = 90;
const MAX_DAYS = 3650;
const DAY_IN_MILLISECONDS = 24 * 60 * 60 * 1000;

/**
 * Customers who bought before but not in the chosen number of days, those who went longest
 * without buying first. The contacts of customers who refused commercial contact never reach the
 * screen.
 */
@Component({
  selector: 'app-inactive-customers',
  imports: [
    CurrencyPipe,
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    Checkbox,
    InputNumber,
    Message,
    TableModule,
    Tag,
  ],
  templateUrl: './inactive-customers.html',
})
export class InactiveCustomers {
  private readonly customersService = inject(CustomersService);

  protected readonly pageSize = 20;
  protected readonly maxDays = MAX_DAYS;
  protected readonly formatPhone = formatPhone;

  protected readonly days = new FormControl<number | null>(DEFAULT_DAYS);
  protected readonly onlyAcceptingContact = new FormControl(false, { nonNullable: true });

  protected readonly customers = signal<InactiveCustomer[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly daysError = signal<string | null>(null);

  constructor() {
    // A new filter starts again from the first page.
    merge(
      this.days.valueChanges.pipe(debounceTime(400), distinctUntilChanged()),
      this.onlyAcceptingContact.valueChanges,
    )
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.first.set(0);
        this.load();
      });
  }

  protected channelLabel(channel: ContactChannel): string {
    return CONTACT_CHANNEL_LABELS[channel];
  }

  protected daysSince(dateUtc: string): number {
    return Math.floor((Date.now() - Date.parse(dateUtc)) / DAY_IN_MILLISECONDS);
  }

  /** Called by the table on its first render and on every page change. */
  protected onPage(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected load(): void {
    const days = this.days.value;
    if (!days || days < 1 || days > MAX_DAYS) {
      this.daysError.set('Informe um período de 1 a 3.650 dias.');
      return;
    }
    this.daysError.set(null);
    this.loading.set(true);
    this.loadError.set(null);

    this.customersService
      .searchInactive({
        days,
        onlyAcceptingContact: this.onlyAcceptingContact.value,
        page: Math.floor(this.first() / this.pageSize) + 1,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: (result) => {
          this.customers.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar os clientes.'));
          this.loading.set(false);
        },
      });
  }
}
