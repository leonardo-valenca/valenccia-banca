import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonDirective } from 'primeng/button';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Paginator } from 'primeng/paginator';
import { Select } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { Tag } from 'primeng/tag';
import { PaginatorState } from 'primeng/types/paginator';
import { debounceTime, distinctUntilChanged, merge } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { CategoriesService, Category } from '../categories/categories.service';
import { MovementKind, StockMovementDialog, StockTarget } from './stock-movement-dialog';
import {
  LOW_STOCK_STATUS_PARAM,
  StockChange,
  StockProduct,
  StockService,
  StockVariant,
} from './stock.service';

type StatusFilter = 'active' | 'inactive' | 'all' | 'lowStock';

const STATUS_VALUES: Record<StatusFilter, boolean | null> = {
  active: true,
  inactive: false,
  all: null,
  lowStock: true,
};

/** A variant row of the table, with the product it is grouped under. */
export interface StockRow extends StockVariant {
  productId: string;
  productName: string;
  categoryName: string;
  productIsActive: boolean;
}

@Component({
  selector: 'app-stock',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    InputText,
    Message,
    Paginator,
    Select,
    TableModule,
    Tag,
    StockMovementDialog,
  ],
  templateUrl: './stock.html',
})
export class Stock {
  private readonly stockService = inject(StockService);
  private readonly categoriesService = inject(CategoriesService);
  private readonly messageService = inject(MessageService);

  /** Attendants consult balances and history; only administrators record entries and adjustments. */
  protected readonly canRecord = inject(AuthService).isAdministrator;

  /** Products per page; each brings all of its matching variants. */
  protected readonly pageSize = 10;

  protected readonly statusOptions: { label: string; value: StatusFilter }[] = [
    { label: 'Ativos', value: 'active' },
    { label: 'Inativos', value: 'inactive' },
    { label: 'Todos', value: 'all' },
    { label: 'Estoque baixo', value: 'lowStock' },
  ];

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly categoryId = new FormControl<string | null>(null);
  protected readonly status = new FormControl<StatusFilter>(
    inject(ActivatedRoute).snapshot.queryParamMap.get('situacao') === LOW_STOCK_STATUS_PARAM
      ? 'lowStock'
      : 'active',
    { nonNullable: true },
  );

  private readonly categories = signal<Category[]>([]);
  protected readonly categoryOptions = computed(() =>
    this.categories().map((category) => ({
      label: category.isActive ? category.name : `${category.name} (inativa)`,
      value: category.id,
    })),
  );

  private readonly products = signal<StockProduct[]>([]);
  protected readonly rows = computed<StockRow[]>(() =>
    this.products().flatMap((product) =>
      product.variants.map((variant) => ({
        ...variant,
        productId: product.id,
        productName: product.name,
        categoryName: product.categoryName,
        productIsActive: product.isActive,
      })),
    ),
  );
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

  protected readonly dialogVisible = signal(false);
  protected readonly dialogKind = signal<MovementKind>('entry');
  protected readonly dialogTarget = signal<StockTarget | null>(null);

  constructor() {
    this.categoriesService.list().subscribe({
      next: (categories) => this.categories.set(categories),
      error: (error: unknown) =>
        this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar as categorias.')),
    });

    // A new filter starts again from the first page.
    merge(
      this.search.valueChanges.pipe(debounceTime(300), distinctUntilChanged()),
      this.categoryId.valueChanges,
      this.status.valueChanges,
    )
      .pipe(takeUntilDestroyed())
      .subscribe(() => {
        this.first.set(0);
        this.load();
      });

    this.load();
  }

  protected onPage(event: PaginatorState): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.stockService
      .search({
        search: this.search.value,
        categoryId: this.categoryId.value,
        isActive: STATUS_VALUES[this.status.value],
        lowStock: this.status.value === 'lowStock',
        page: Math.floor(this.first() / this.pageSize) + 1,
        pageSize: this.pageSize,
      })
      .subscribe({
        next: (result) => {
          this.products.set(result.items);
          this.totalCount.set(result.totalCount);
          this.loading.set(false);
        },
        error: (error: unknown) => {
          this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar o estoque.'));
          this.loading.set(false);
        },
      });
  }

  /** Entries need an active variant of an active product; adjustments don't. */
  protected canReceive(row: StockRow): boolean {
    return row.isActive && row.productIsActive;
  }

  protected openMovement(row: StockRow, kind: MovementKind): void {
    this.dialogTarget.set({
      variantId: row.id,
      productName: row.productName,
      color: row.color,
      size: row.size,
      sku: row.sku,
      stockQuantity: row.stockQuantity,
    });
    this.dialogKind.set(kind);
    this.dialogVisible.set(true);
  }

  protected onRecorded(change: StockChange): void {
    const target = this.dialogTarget();
    this.products.update((products) =>
      products.map((product) => ({
        ...product,
        variants: product.variants.map((variant) =>
          variant.id === change.variantId
            ? { ...variant, stockQuantity: change.stockQuantity }
            : variant,
        ),
      })),
    );
    this.messageService.add({
      severity: 'success',
      summary: `${this.dialogKind() === 'entry' ? 'Entrada registrada' : 'Ajuste registrado'}. Saldo de ${target?.sku}: ${change.stockQuantity}.`,
    });
  }
}
