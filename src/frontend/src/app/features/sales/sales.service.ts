import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { PagedResult } from '../products/products.service';

export type PaymentMethod = 'Cash' | 'Pix' | 'DebitCard' | 'CreditCard' | 'Other';

/** Recorded for information only; the application never charges a payment. */
export const PAYMENT_METHOD_LABELS: Record<PaymentMethod, string> = {
  Cash: 'Dinheiro',
  Pix: 'Pix',
  DebitCard: 'Cartão de débito',
  CreditCard: 'Cartão de crédito',
  Other: 'Outro',
};

export interface SaleListItem {
  id: string;
  number: number;
  createdAtUtc: string;
  customerId: string | null;
  customerName: string | null;
  operatorName: string;
  paymentMethod: PaymentMethod;
  pieceCount: number;
  total: number;
  isCancelled: boolean;
}

export interface SaleItem {
  variantId: string;
  productId: string;
  productName: string;
  modelCode: string;
  color: string;
  size: string;
  sku: string;
  quantity: number;
  unitPrice: number;
  subtotal: number;
}

export interface SaleCancellation {
  cancelledAtUtc: string;
  cancelledByName: string;
  reason: string;
}

export interface Sale {
  id: string;
  number: number;
  createdAtUtc: string;
  customerId: string | null;
  customerName: string | null;
  operatorName: string;
  paymentMethod: PaymentMethod;
  total: number;
  items: SaleItem[];
  cancellation: SaleCancellation | null;
}

/** Only what was sold and how many: the server prices every item from the catalog. */
export interface SaleLine {
  variantId: string;
  quantity: number;
}

export interface NewSale {
  customerId: string | null;
  paymentMethod: PaymentMethod;
  items: SaleLine[];
}

/** Search matches the sale number or the customer's name. `from` is inclusive and `to` exclusive. */
export interface SaleSearch {
  search: string;
  customerId: string | null;
  from: Date | null;
  to: Date | null;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class SalesService {
  private readonly http = inject(HttpClient);

  search(criteria: SaleSearch): Observable<PagedResult<SaleListItem>> {
    let params = new HttpParams().set('page', criteria.page).set('pageSize', criteria.pageSize);

    if (criteria.search.trim()) {
      params = params.set('search', criteria.search.trim());
    }
    if (criteria.customerId) {
      params = params.set('customerId', criteria.customerId);
    }
    if (criteria.from) {
      params = params.set('from', criteria.from.toISOString());
    }
    if (criteria.to) {
      params = params.set('to', criteria.to.toISOString());
    }

    return this.http.get<PagedResult<SaleListItem>>('/api/sales', { params });
  }

  get(id: string): Observable<Sale> {
    return this.http.get<Sale>(`/api/sales/${id}`);
  }

  register(sale: NewSale): Observable<Sale> {
    return this.http.post<Sale>('/api/sales', sale);
  }

  /** Returns the pieces to the stock and keeps the sale in the history, marked as cancelled. */
  cancel(id: string, reason: string): Observable<Sale> {
    return this.http.post<Sale>(`/api/sales/${id}/cancel`, { reason });
  }
}
