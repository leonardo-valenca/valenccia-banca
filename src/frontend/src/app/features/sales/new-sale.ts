import { CurrencyPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MessageService } from 'primeng/api';
import { AutoComplete, AutoCompleteCompleteEvent } from 'primeng/autocomplete';
import { ButtonDirective } from 'primeng/button';
import { InputNumber } from 'primeng/inputnumber';
import { InputText } from 'primeng/inputtext';
import { Message } from 'primeng/message';
import { Select } from 'primeng/select';
import { debounceTime, distinctUntilChanged } from 'rxjs';

import { extractErrorMessage } from '../../core/auth/error-utils';
import { Customer, CustomerListItem, CustomersService } from '../customers/customers.service';
import { formatPhone } from '../customers/phone';
import { StockProduct, StockService, StockVariant } from '../stock/stock.service';
import { QuickCustomerDialog } from './quick-customer-dialog';
import { PAYMENT_METHOD_LABELS, PaymentMethod, SalesService } from './sales.service';

const MAX_QUANTITY = 9999;
const RESULTS_PAGE_SIZE = 8;

/** A line of the sale being put together. The price shown is the catalog's; the server sets the final one. */
export interface CartItem {
  variantId: string;
  productName: string;
  color: string;
  size: string;
  sku: string;
  unitPrice: number;
  available: number;
  quantity: number;
}

/** The counter screen: finds pieces by name, model code or SKU and registers the sale. */
@Component({
  selector: 'app-new-sale',
  imports: [
    CurrencyPipe,
    FormsModule,
    ReactiveFormsModule,
    RouterLink,
    AutoComplete,
    ButtonDirective,
    InputNumber,
    InputText,
    Message,
    Select,
    QuickCustomerDialog,
  ],
  templateUrl: './new-sale.html',
})
export class NewSale {
  private readonly stockService = inject(StockService);
  private readonly customersService = inject(CustomersService);
  private readonly salesService = inject(SalesService);
  private readonly messageService = inject(MessageService);
  private readonly router = inject(Router);

  protected readonly formatPhone = formatPhone;
  protected readonly maxQuantity = MAX_QUANTITY;

  protected readonly paymentOptions = (Object.keys(PAYMENT_METHOD_LABELS) as PaymentMethod[]).map(
    (method) => ({ label: PAYMENT_METHOD_LABELS[method], value: method }),
  );

  protected readonly search = new FormControl('', { nonNullable: true });
  protected readonly results = signal<StockProduct[]>([]);
  protected readonly searchMessage = signal<string | null>(null);

  protected readonly cart = signal<CartItem[]>([]);
  protected readonly total = computed(() =>
    this.cart().reduce((sum, item) => sum + item.unitPrice * item.quantity, 0),
  );
  protected readonly pieceCount = computed(() =>
    this.cart().reduce((sum, item) => sum + item.quantity, 0),
  );

  protected readonly customer = new FormControl<CustomerListItem | null>(null);
  protected readonly customerSuggestions = signal<CustomerListItem[]>([]);
  protected readonly customerDialogVisible = signal(false);

  protected readonly paymentMethod = new FormControl<PaymentMethod | null>(null);

  protected readonly submitted = signal(false);
  protected readonly saving = signal(false);
  protected readonly formError = signal<string | null>(null);

  constructor() {
    this.search.valueChanges
      .pipe(debounceTime(300), distinctUntilChanged(), takeUntilDestroyed())
      .subscribe((text) => this.findProducts(text));
  }

  /** Enter adds the piece whose SKU was typed in full, as a barcode reader would. */
  protected addTypedSku(event: Event): void {
    event.preventDefault();
    const sku = this.search.value.trim().toUpperCase();
    if (!sku) {
      return;
    }

    this.searchActive(sku).subscribe({
      next: (result) => {
        for (const product of result.items) {
          const variant = product.variants.find((candidate) => candidate.sku === sku);
          if (variant) {
            this.add(product, variant);
            this.search.setValue('', { emitEvent: false });
            this.results.set([]);
            this.searchMessage.set(null);
            return;
          }
        }
        this.results.set(result.items);
        this.searchMessage.set(
          result.items.length === 0 ? `Nenhuma peça ativa encontrada para ${sku}.` : null,
        );
      },
      error: (error: unknown) => this.searchMessage.set(extractErrorMessage(error)),
    });
  }

  protected add(product: StockProduct, variant: StockVariant): void {
    if (variant.stockQuantity === 0) {
      return;
    }

    this.cart.update((items) => {
      const existing = items.find((item) => item.variantId === variant.id);
      if (existing) {
        return items.map((item) =>
          item === existing
            ? { ...item, quantity: Math.min(item.quantity + 1, MAX_QUANTITY) }
            : item,
        );
      }

      return [
        ...items,
        {
          variantId: variant.id,
          productName: product.name,
          color: variant.color,
          size: variant.size,
          sku: variant.sku,
          unitPrice: product.price,
          available: variant.stockQuantity,
          quantity: 1,
        },
      ];
    });
    this.formError.set(null);
  }

  protected inCart(variantId: string): number {
    return this.cart().find((item) => item.variantId === variantId)?.quantity ?? 0;
  }

  protected setQuantity(variantId: string, quantity: number | null): void {
    const bounded = Math.min(Math.max(quantity ?? 1, 1), MAX_QUANTITY);
    this.cart.update((items) =>
      items.map((item) => (item.variantId === variantId ? { ...item, quantity: bounded } : item)),
    );
  }

  protected remove(variantId: string): void {
    this.cart.update((items) => items.filter((item) => item.variantId !== variantId));
  }

  protected searchCustomers(event: AutoCompleteCompleteEvent): void {
    this.customersService
      .search({ search: event.query, isActive: true, page: 1, pageSize: RESULTS_PAGE_SIZE })
      .subscribe({
        next: (result) => this.customerSuggestions.set(result.items),
        error: () => this.customerSuggestions.set([]),
      });
  }

  protected useCreatedCustomer(customer: Customer): void {
    this.customer.setValue({
      id: customer.id,
      name: customer.name,
      phone: customer.phone,
      email: customer.email,
      acceptsCommercialContact: customer.acceptsCommercialContact,
      isActive: customer.isActive,
      isAnonymized: customer.isAnonymized,
    });
  }

  protected confirm(): void {
    this.submitted.set(true);
    this.formError.set(null);

    const paymentMethod = this.paymentMethod.value;
    if (this.cart().length === 0) {
      this.formError.set('Inclua ao menos uma peça na venda.');
      return;
    }
    if (!paymentMethod) {
      return;
    }

    this.saving.set(true);
    this.salesService
      .register({
        customerId: this.customer.value?.id ?? null,
        paymentMethod,
        items: this.cart().map(({ variantId, quantity }) => ({ variantId, quantity })),
      })
      .subscribe({
        next: (sale) => {
          this.saving.set(false);
          this.messageService.add({
            severity: 'success',
            summary: `Venda nº ${sale.number} registrada.`,
          });
          this.router.navigate(['/vendas', sale.id]);
        },
        error: (error: unknown) => {
          this.saving.set(false);
          this.formError.set(extractErrorMessage(error));
        },
      });
  }

  private findProducts(text: string): void {
    const query = text.trim();
    this.searchMessage.set(null);
    if (query.length < 2) {
      this.results.set([]);
      return;
    }

    this.searchActive(query).subscribe({
      next: (result) => {
        this.results.set(result.items);
        if (result.items.length === 0) {
          this.searchMessage.set(`Nenhuma peça ativa encontrada para ${query}.`);
        }
      },
      error: (error: unknown) => this.searchMessage.set(extractErrorMessage(error)),
    });
  }

  private searchActive(query: string) {
    return this.stockService.search({
      search: query,
      categoryId: null,
      isActive: true,
      page: 1,
      pageSize: RESULTS_PAGE_SIZE,
    });
  }
}
