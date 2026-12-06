import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { PagedResult } from '../products/products.service';

/** The value of the `situacao` query parameter that opens the stock list on the low stock filter. */
export const LOW_STOCK_STATUS_PARAM = 'estoque-baixo';

export interface StockVariant {
  id: string;
  color: string;
  size: string;
  sku: string;
  isActive: boolean;
  stockQuantity: number;
}

export interface StockProduct {
  id: string;
  modelCode: string;
  name: string;
  categoryName: string;
  price: number;
  isActive: boolean;
  variants: StockVariant[];
}

export type StockMovementType = 'Entry' | 'Adjustment' | 'Sale' | 'SaleCancellation' | 'Import';

export interface StockMovement {
  id: string;
  variantId: string;
  productName: string;
  color: string;
  size: string;
  sku: string;
  type: StockMovementType;
  /** Positive when it added to the balance, negative when it took from it. */
  quantity: number;
  balanceAfter: number;
  reason: string | null;
  /** The sale a sale or a sale cancellation belongs to. */
  saleId: string | null;
  saleNumber: number | null;
  /** The spreadsheet an import movement came from. */
  importFileName: string | null;
  createdByName: string;
  createdAtUtc: string;
}

export interface StockChange {
  movementId: string;
  variantId: string;
  stockQuantity: number;
}

/**
 * Paged by product. A name or model code match brings every variant, a SKU match only the
 * matching ones.
 */
export interface StockSearch {
  search: string;
  categoryId: string | null;
  isActive: boolean | null;
  /** Only active variants of active products with fewer pieces than the store's low stock limit. */
  lowStock?: boolean;
  page: number;
  pageSize: number;
}

/** `from` is inclusive and `to` exclusive. */
export interface StockMovementSearch {
  variantId: string | null;
  search: string;
  type: StockMovementType | null;
  from: Date | null;
  to: Date | null;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class StockService {
  private readonly http = inject(HttpClient);

  search(criteria: StockSearch): Observable<PagedResult<StockProduct>> {
    let params = new HttpParams().set('page', criteria.page).set('pageSize', criteria.pageSize);

    if (criteria.search.trim()) {
      params = params.set('search', criteria.search.trim());
    }
    if (criteria.categoryId) {
      params = params.set('categoryId', criteria.categoryId);
    }
    if (criteria.isActive !== null) {
      params = params.set('isActive', criteria.isActive);
    }
    if (criteria.lowStock) {
      params = params.set('lowStock', true);
    }

    return this.http.get<PagedResult<StockProduct>>('/api/stock', { params });
  }

  movements(criteria: StockMovementSearch): Observable<PagedResult<StockMovement>> {
    let params = new HttpParams().set('page', criteria.page).set('pageSize', criteria.pageSize);

    if (criteria.variantId) {
      params = params.set('variantId', criteria.variantId);
    }
    if (criteria.search.trim()) {
      params = params.set('search', criteria.search.trim());
    }
    if (criteria.type) {
      params = params.set('type', criteria.type);
    }
    if (criteria.from) {
      params = params.set('from', criteria.from.toISOString());
    }
    if (criteria.to) {
      params = params.set('to', criteria.to.toISOString());
    }

    return this.http.get<PagedResult<StockMovement>>('/api/stock/movements', { params });
  }

  recordEntry(variantId: string, quantity: number): Observable<StockChange> {
    return this.http.post<StockChange>(`/api/stock/variants/${variantId}/entries`, { quantity });
  }

  /** A positive quantity adds to the balance and a negative one takes from it. */
  recordAdjustment(variantId: string, quantity: number, reason: string): Observable<StockChange> {
    return this.http.post<StockChange>(`/api/stock/variants/${variantId}/adjustments`, {
      quantity,
      reason,
    });
  }
}
