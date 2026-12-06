import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

/** Cancelled sales are left out of every figure. */
export interface SalesPeriod {
  saleCount: number;
  pieceCount: number;
  total: number;
}

export interface BestSellingVariant {
  variantId: string;
  productId: string;
  productName: string;
  color: string;
  size: string;
  sku: string;
  quantity: number;
}

export interface LowStockVariant {
  variantId: string;
  productId: string;
  productName: string;
  color: string;
  size: string;
  sku: string;
  stockQuantity: number;
}

/** Counts only the variants a sale can take: active, of an active product. */
export interface StockOverview {
  variantCount: number;
  pieceCount: number;
  outOfStockCount: number;
  /** Variants with fewer pieces than this are low stock; 0 means the alert is off. */
  lowStockThreshold: number;
  lowStockCount: number;
  /** The lowest balances first, at most ten. */
  lowStockVariants: LowStockVariant[];
}

export interface Overview {
  today: SalesPeriod;
  last7Days: SalesPeriod;
  last30Days: SalesPeriod;
  /** Last 30 days, most pieces sold first, at most five. */
  bestSellingVariants: BestSellingVariant[];
  stock: StockOverview;
}

@Injectable({ providedIn: 'root' })
export class OverviewService {
  private readonly http = inject(HttpClient);

  /** The server does not know the store's time zone, so the client says when its day started. */
  get(todayStart: Date): Observable<Overview> {
    const params = new HttpParams().set('todayStart', todayStart.toISOString());
    return this.http.get<Overview>('/api/overview', { params });
  }
}
