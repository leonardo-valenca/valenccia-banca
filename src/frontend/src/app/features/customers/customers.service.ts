import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { PagedResult } from '../products/products.service';

export type ContactChannel = 'WhatsApp' | 'PhoneCall' | 'Email';

export const CONTACT_CHANNEL_LABELS: Record<ContactChannel, string> = {
  WhatsApp: 'WhatsApp',
  PhoneCall: 'Ligação',
  Email: 'E-mail',
};

export interface CustomerListItem {
  id: string;
  name: string;
  phone: string | null;
  email: string | null;
  acceptsCommercialContact: boolean;
  isActive: boolean;
  isAnonymized: boolean;
}

export interface Customer {
  id: string;
  name: string;
  phone: string | null;
  email: string | null;
  preferredChannel: ContactChannel | null;
  acceptsCommercialContact: boolean;
  commercialContactRecordedAtUtc: string;
  commercialContactRecordedByName: string;
  isActive: boolean;
  isAnonymized: boolean;
  createdAtUtc: string;
  purchases: CustomerPurchases;
}

/** Cancelled sales are left out. */
export interface CustomerPurchases {
  count: number;
  total: number;
  lastAtUtc: string | null;
}

/** Contacts and channel come empty when the customer doesn't accept commercial contact. */
export interface InactiveCustomer {
  id: string;
  name: string;
  phone: string | null;
  email: string | null;
  preferredChannel: ContactChannel | null;
  acceptsCommercialContact: boolean;
  lastPurchaseAtUtc: string;
  purchaseCount: number;
  purchaseTotal: number;
}

/** Customers who bought before but not in the last `days` days. */
export interface InactiveCustomerSearch {
  days: number;
  onlyAcceptingContact: boolean;
  page: number;
  pageSize: number;
}

/** The server normalizes the phone and records who changed the commercial contact choice. */
export interface CustomerFields {
  name: string;
  phone: string | null;
  email: string | null;
  preferredChannel: ContactChannel | null;
  acceptsCommercialContact: boolean;
}

/** Search matches the name, the email, or the phone when typed like one. */
export interface CustomerSearch {
  search: string;
  isActive: boolean | null;
  page: number;
  pageSize: number;
}

@Injectable({ providedIn: 'root' })
export class CustomersService {
  private readonly http = inject(HttpClient);

  search(criteria: CustomerSearch): Observable<PagedResult<CustomerListItem>> {
    let params = new HttpParams().set('page', criteria.page).set('pageSize', criteria.pageSize);

    if (criteria.search.trim()) {
      params = params.set('search', criteria.search.trim());
    }
    if (criteria.isActive !== null) {
      params = params.set('isActive', criteria.isActive);
    }

    return this.http.get<PagedResult<CustomerListItem>>('/api/customers', { params });
  }

  /** Those who went longest without buying come first. */
  searchInactive(criteria: InactiveCustomerSearch): Observable<PagedResult<InactiveCustomer>> {
    const params = new HttpParams()
      .set('days', criteria.days)
      .set('onlyAcceptingContact', criteria.onlyAcceptingContact)
      .set('page', criteria.page)
      .set('pageSize', criteria.pageSize);

    return this.http.get<PagedResult<InactiveCustomer>>('/api/customers/inactive', { params });
  }

  get(id: string): Observable<Customer> {
    return this.http.get<Customer>(`/api/customers/${id}`);
  }

  create(fields: CustomerFields): Observable<Customer> {
    return this.http.post<Customer>('/api/customers', fields);
  }

  update(id: string, fields: CustomerFields): Observable<Customer> {
    return this.http.put<Customer>(`/api/customers/${id}`, fields);
  }

  setActive(id: string, isActive: boolean): Observable<void> {
    return this.http.post<void>(`/api/customers/${id}/${isActive ? 'activate' : 'deactivate'}`, {});
  }

  anonymize(id: string): Observable<void> {
    return this.http.post<void>(`/api/customers/${id}/anonymize`, {});
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(`/api/customers/${id}`);
  }
}
