import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, switchMap, throwError } from 'rxjs';

import { AuthService } from './auth.service';
import { LoginNavigationState } from './models';

// A 401 from these is a real authentication failure, and retrying /refresh itself would loop.
const REFRESH_EXEMPT_PATHS = [
  '/api/authentication/login',
  '/api/authentication/refresh',
  '/api/authentication/logout',
];

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const credentialedReq = req.clone({ withCredentials: true });

  if (REFRESH_EXEMPT_PATHS.some((path) => req.url.includes(path))) {
    return next(credentialedReq);
  }

  return next(credentialedReq).pipe(
    catchError((error: unknown) => {
      if (!(error instanceof HttpErrorResponse) || error.status !== 401) {
        return throwError(() => error);
      }

      return authService.refreshOnce().pipe(
        catchError((refreshError: unknown) => {
          // The session ended on the server (expired, revoked or the user was deactivated) while
          // the app still showed it as open. Only the first of several failed requests gets here
          // with a session to clear, so the redirect happens once.
          if (authService.isAuthenticated()) {
            authService.clearSession();
            const state: LoginNavigationState = { sessionExpired: true };
            router.navigateByUrl('/login', { state });
          }

          return throwError(() => refreshError);
        }),
        switchMap(() => next(credentialedReq)),
      );
    }),
  );
};
