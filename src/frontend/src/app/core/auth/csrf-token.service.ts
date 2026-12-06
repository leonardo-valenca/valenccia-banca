import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, catchError, map, shareReplay, throwError } from 'rxjs';

interface CsrfTokenResponse {
  token: string;
}

/**
 * Holds the CSRF token for this page in memory. The API's cookie belongs to the API's subdomain,
 * where script on the app's subdomain can't read it, so the token comes from the response body.
 */
@Injectable({ providedIn: 'root' })
export class CsrfTokenService {
  private readonly http = inject(HttpClient);

  private token$: Observable<string> | null = null;

  /** Fetched on the first state changing request and shared by every request after it. */
  token(): Observable<string> {
    this.token$ ??= this.http.get<CsrfTokenResponse>('/api/csrf-token').pipe(
      map((response) => response.token),
      catchError((error: unknown) => {
        this.token$ = null;
        return throwError(() => error);
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );

    return this.token$;
  }
}
