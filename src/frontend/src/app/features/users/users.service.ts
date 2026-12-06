import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { UserRole } from '../../core/auth/models';

export interface StoreUser {
  id: string;
  name: string;
  email: string;
  role: UserRole;
  isActive: boolean;
  createdAtUtc: string;
}

export interface NewUser {
  name: string;
  email: string;
  role: UserRole;
  password: string;
}

@Injectable({ providedIn: 'root' })
export class UsersService {
  private readonly http = inject(HttpClient);

  list(): Observable<StoreUser[]> {
    return this.http.get<StoreUser[]>('/api/users');
  }

  create(user: NewUser): Observable<StoreUser> {
    return this.http.post<StoreUser>('/api/users', user);
  }

  setActive(id: string, isActive: boolean): Observable<void> {
    return this.http.post<void>(`/api/users/${id}/${isActive ? 'activate' : 'deactivate'}`, {});
  }
}
