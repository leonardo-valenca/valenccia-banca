import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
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

import { AuthService } from '../../core/auth/auth.service';
import { extractErrorMessage } from '../../core/auth/error-utils';
import { CategoriesService, Category } from '../categories/categories.service';
import { ProductListItem, ProductsService } from './products.service';

type StatusFilter = 'active' | 'inactive' | 'all';

const STATUS_VALUES: Record<StatusFilter, boolean | null> = {
  active: true,
  inactive: false,
  all: null,
};

@Component({
  selector: 'app-products',
  imports: [
    CurrencyPipe,
    ReactiveFormsModule,
    RouterLink,
    ButtonDirective,
    InputText,
    Message,
    Select,
    TableModule,
    Tag,
  ],
  templateUrl: './products.html',
})
export class Products {
  private readonly productsService = inject(ProductsService);
  private readonly categoriesService = inject(CategoriesService);

  /** Attendants consult the catalog; only administrators register products. */
  protected readonly canCreate = inject(AuthService).isAdministrator;

  protected readonly pageSize = 20;

  protected readonly statusOptions: { label: string; value: StatusFilter }[] = [
    { label: 'Ativos', value: 'active' },
    { label: 'Inativos', value: 'inactive' },
    { label: 'Todos', value: 'all' },
  ];

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly categoryId = new FormControl<string | null>(null);
  protected readonly status = new FormControl<StatusFilter>('active', { nonNullable: true });

  private readonly categories = signal<Category[]>([]);
  protected readonly categoryOptions = computed(() =>
    this.categories().map((category) => ({
      label: category.isActive ? category.name : `${category.name} (inativa)`,
      value: category.id,
    })),
  );

  protected readonly products = signal<ProductListItem[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly first = signal(0);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);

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
  }

  /** Called by the table on its first render and on every page change. */
  protected onPage(event: TableLazyLoadEvent): void {
    this.first.set(event.first ?? 0);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.loadError.set(null);

    this.productsService
      .search({
        search: this.search.value,
        categoryId: this.categoryId.value,
        isActive: STATUS_VALUES[this.status.value],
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
          this.loadError.set(extractErrorMessage(error, 'Não foi possível carregar os produtos.'));
          this.loading.set(false);
        },
      });
  }
}
