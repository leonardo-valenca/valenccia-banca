import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

export interface Category {
  id: string;
  name: string;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class CategoriesService {
  private readonly http = inject(HttpClient);

  list(): Observable<Category[]> {
    return this.http.get<Category[]>('/api/categories');
  }

  create(name: string): Observable<Category> {
    return this.http.post<Category>('/api/categories', { name });
  }

  rename(id: string, name: string): Observable<void> {
    return this.http.put<void>(`/api/categories/${id}`, { name });
  }

  setActive(id: string, isActive: boolean): Observable<void> {
    return this.http.post<void>(
      `/api/categories/${id}/${isActive ? 'activate' : 'deactivate'}`,
      {},
    );
  }
}
