import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, finalize, of, shareReplay, tap } from 'rxjs';

import { SessionUser } from './models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);

  private readonly currentUserSignal = signal<SessionUser | null>(null);

  private refreshInProgress$: Observable<SessionUser> | null = null;

  readonly currentUser = this.currentUserSignal.asReadonly();
  readonly isAuthenticated = computed(() => this.currentUserSignal() !== null);
  readonly isAdministrator = computed(() => this.currentUserSignal()?.role === 'Administrator');

  /** Loads the session from the cookies, if any. Also used to pick up changes such as a new store name. */
  loadSession(): Observable<SessionUser | null> {
    return this.http.get<SessionUser>('/api/authentication/me').pipe(
      tap((user) => this.currentUserSignal.set(user)),
      catchError(() => {
        this.currentUserSignal.set(null);
        return of(null);
      }),
    );
  }

  login(email: string, password: string): Observable<SessionUser> {
    return this.http
      .post<SessionUser>('/api/authentication/login', { email, password })
      .pipe(tap((user) => this.currentUserSignal.set(user)));
  }

  refresh(): Observable<SessionUser> {
    return this.http
      .post<SessionUser>('/api/authentication/refresh', {})
      .pipe(tap((user) => this.currentUserSignal.set(user)));
  }

  /**
   * Shares one refresh request among concurrent callers. Refresh tokens rotate on every use, so a
   * second, independent refresh would present a token that was just rotated, which the server
   * treats as theft and answers by ending every session of the user.
   */
  refreshOnce(): Observable<SessionUser> {
    this.refreshInProgress$ ??= this.refresh().pipe(
      finalize(() => {
        this.refreshInProgress$ = null;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );

    return this.refreshInProgress$;
  }

  logout(): Observable<void> {
    return this.http
      .post<void>('/api/authentication/logout', {})
      .pipe(tap(() => this.clearSession()));
  }

  /** The server ends every session of the user on success, this one included. */
  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http
      .post<void>('/api/authentication/change-password', { currentPassword, newPassword })
      .pipe(tap(() => this.clearSession()));
  }

  /** Succeeds for any well formed email, so the answer never reveals whether an account uses it. */
  forgotPassword(email: string): Observable<void> {
    return this.http.post<void>('/api/authentication/forgot-password', { email });
  }

  /** The server ends every session of the user on success, and clears this browser's session cookies. */
  resetPassword(userId: string, token: string, newPassword: string): Observable<void> {
    return this.http
      .post<void>('/api/authentication/reset-password', { userId, token, newPassword })
      .pipe(tap(() => this.clearSession()));
  }

  clearSession(): void {
    this.currentUserSignal.set(null);
  }
}
