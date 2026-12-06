import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface StoreSettings {
  name: string;
  /** Variants with fewer pieces than this are flagged as low stock; 0 turns the alert off. */
  lowStockThreshold: number;
}

@Injectable({ providedIn: 'root' })
export class StoreService {
  private readonly http = inject(HttpClient);

  get(): Observable<StoreSettings> {
    return this.http.get<StoreSettings>('/api/store');
  }

  rename(name: string): Observable<void> {
    return this.http.put<void>('/api/store', { name });
  }

  changeLowStockThreshold(lowStockThreshold: number): Observable<void> {
    return this.http.put<void>('/api/store/low-stock-threshold', { lowStockThreshold });
  }
}
