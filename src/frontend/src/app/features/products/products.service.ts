import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface ProductVariant {
  id: string;
  color: string;
  size: string;
  sku: string;
  isActive: boolean;
  stockQuantity: number;
}

export interface Product {
  id: string;
  categoryId: string;
  modelCode: string;
  name: string;
  description: string | null;
  price: number;
  isActive: boolean;
  createdAtUtc: string;
  variants: ProductVariant[];
}

export interface ProductListItem {
  id: string;
  modelCode: string;
  name: string;
  categoryName: string;
  price: number;
  isActive: boolean;
  variantCount: number;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface ProductFields {
  categoryId: string;
  name: string;
  description: string | null;
  price: number;
}

/** The model code is chosen when the product is created and never changes afterwards. */
export interface NewProduct extends ProductFields {
  modelCode: string;
}

export interface VariantIdentity {
  color: string;
  size: string;
  sku: string;
}

/** A positive initial stock is saved as a stock entry by the user creating the variant. */
export interface NewVariant extends VariantIdentity {
  initialStock: number;
}

/** Search matches the product name, its model code or any of its SKUs. */
export interface ProductSearch {
  search: string;
  categoryId: string | null;
  isActive: boolean | null;
  page: number;
  pageSize: number;
}

export interface VariantValues {
  colors: string[];
  sizes: string[];
}

@Injectable({ providedIn: 'root' })
export class ProductsService {
  private readonly http = inject(HttpClient);

  search(criteria: ProductSearch): Observable<PagedResult<ProductListItem>> {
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

    return this.http.get<PagedResult<ProductListItem>>('/api/products', { params });
  }

  get(id: string): Observable<Product> {
    return this.http.get<Product>(`/api/products/${id}`);
  }

  variantValues(): Observable<VariantValues> {
    return this.http.get<VariantValues>('/api/products/variant-values');
  }

  create(product: NewProduct, variants: NewVariant[]): Observable<Product> {
    return this.http.post<Product>('/api/products', { ...product, variants });
  }

  update(id: string, fields: ProductFields): Observable<void> {
    return this.http.put<void>(`/api/products/${id}`, fields);
  }

  setActive(id: string, isActive: boolean): Observable<void> {
    return this.http.post<void>(`/api/products/${id}/${isActive ? 'activate' : 'deactivate'}`, {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/products/${id}`);
  }

  /** Answers with the whole product, variants in their final order. */
  addVariants(id: string, variants: NewVariant[]): Observable<Product> {
    return this.http.post<Product>(`/api/products/${id}/variants`, { variants });
  }

  setVariantActive(id: string, variantId: string, isActive: boolean): Observable<void> {
    return this.http.post<void>(
      `/api/products/${id}/variants/${variantId}/${isActive ? 'activate' : 'deactivate'}`,
      {},
    );
  }

  deleteVariant(id: string, variantId: string): Observable<void> {
    return this.http.delete<void>(`/api/products/${id}/variants/${variantId}`);
  }
}
