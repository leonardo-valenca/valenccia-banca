import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { ButtonDirective } from 'primeng/button';
import { DatePicker } from 'primeng/datepicker';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { TableLazyLoadEvent, TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { debounceTime, distinctUntilChanged, merge } from 'rxjs';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { StockMovement, StockMovementType, StockService } from './stock.service';

export const MOVEMENT_TYPE_LABELS: Record<StockMovementType, string> = {
  Entry: 'Entrada',
  Adjustment: 'Ajuste',
  Sale: 'Venda',
  SaleCancellation: 'Cancelamento de venda',
  Import: 'Importação',
};

const MOVEMENT_TYPE_SEVERITIES: Record<
  StockMovementType,
  'success' | 'warn' | 'info' | 'secondary'
> = {
  Entry: 'success',
  Adjustment: 'warn',
  Sale: 'info',
  SaleCancellation: 'secondary',
  Import: 'success',
};

function nextDay(date: Date): Date {
  return new Date(date.getFullYear(), date.getMonth(), date.getDate() + 1);
}

/**
 * The stock history, newest first. Opened from a variant, it shows only that variant until the
 * filter is cleared: /estoque/movimentacoes?variantId=...&sku=...
 */
@Component({
  selector: 'app-stock-movements',
  imports: [
    DatePipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    DatePicker,
    InputText,
    Message,
    Select,
    TableModule,
    Tag,
  ],
  templateUrl: './stock-movements.html',
})
export class StockMovements {
  private readonly stockService = inject(StockService);
  private readonly router = inject(Router);

  protected readonly pageSize = 20;

  protected readonly typeOptions: { label: string; value: StockMovementType }[] = [
    { label: 'Entradas', value: 'Entry' },
    { label: 'Ajustes', value: 'Adjustment' },
    { label: 'Vendas', value: 'Sale' },
    { label: 'Cancelamentos de venda', value: 'SaleCancellation' },
    { label: 'Importações', value: 'Import' },
  ];

  private readonly query = inject(ActivatedRoute).snapshot.queryParamMap;
  protected readonly variantId = signal(this.query.get('variantId'));
  protected readonly variantSku = signal(this.query.get('sku'));

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly type = new FormControl<StockMovementType | null>(null);
  protected readonly from = new FormControl<Date | null>(null);
  protected readonly to = new FormControl<Date | null>(null);

  protected readonly movements = signal<StockMovement[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly periodError = signal<string | null>(null);

  constructor() {
    // A new filter starts again from the first page.
    merge(
      this.search.valueChanges.pipe(debounceTime(300), distinctUntilChanged()),
      this.type.valueChanges,
      this.from.valueChanges,
      this.to.valueChanges,
    )
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.first.set(0);
        this.load();
      });
  }

  protected typeLabel(movement: StockMovement): string {
    return MOVEMENT_TYPE_LABELS[movement.type];
  }

  protected typeSeverity(movement: StockMovement): 'success' | 'warn' | 'info' | 'secondary' {
    return MOVEMENT_TYPE_SEVERITIES[movement.type];
  }

  /** Called by the table on its first render and on every page change. */
  protected onPage(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected clearVariant(): void {
    this.variantId.set(null);
    this.variantSku.set(null);
    this.router.navigate([], { replaceUrl: true });
    this.first.set(0);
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

    this.stockService
      .movements({
        variantId: this.variantId(),
        search: this.search.value,
        type: this.type.value,
        from,
        // The last day counts whole, so the period ends at the start of the next one.
        to: to ? nextDay(to) : null,
        page: Math.floor(this.first() / this.pageSize) + 1,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: (result) => {
          this.movements.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loadError.set(
            extractErrorMessage(error, 'Não foi possível carregar as movimentações.'),
          );
          this.loading.set(false);
        },
      });
  }
}
