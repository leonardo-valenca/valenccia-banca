import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { debounceTime, distinctUntilChanged, merge } from 'rxjs';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { CustomerListItem, CustomersService } from './customers.service';
import { formatPhone } from './phone';

type StatusFilter = 'active' | 'inactive' | 'all';

const STATUS_VALUES: Record<StatusFilter, boolean | null> = {
  active: true,
  inactive: false,
  all: null,
};

@Component({
  selector: 'app-customers',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    InputText,
    Message,
    Select,
    TableModule,
    Tag,
  ],
  templateUrl: './customers.html',
})
export class Customers {
  private readonly customersService = inject(CustomersService);

  protected readonly pageSize = 20;
  protected readonly formatPhone = formatPhone;

  protected readonly statusOptions: { label: string; value: StatusFilter }[] = [
    { label: 'Ativos', value: 'active' },
    { label: 'Inativos', value: 'inactive' },
    { label: 'Todos', value: 'all' },
  ];

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly status = new FormControl<StatusFilter>('active', { nonNullable: true });

  protected readonly customers = signal<CustomerListItem[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  constructor() {
    // A new filter starts again from the first page.
    merge(
      this.search.valueChanges.pipe(debounceTime(300), distinctUntilChanged()),
      this.status.valueChanges,
    )
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.first.set(0);
        this.load();
      });
  }

  /** Called by the table on its first render and on every page change. */
  protected onPage(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.customersService
      .search({
        search: this.search.value,
        isActive: STATUS_VALUES[this.status.value],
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
