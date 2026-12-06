import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { switchMap } from 'rxjs';

import { CsrfTokenService } from './csrf-token.service';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

/** Sends the CSRF token on every state changing request to the API, and never anywhere else. */
export const csrfInterceptor: HttpInterceptorFn = (req, next) => {
  if (SAFE_METHODS.has(req.method) || !req.url.startsWith('/api/')) {
    return next(req);
  }

  return inject(CsrfTokenService)
    .token()
    .pipe(switchMap((token) => next(req.clone({ setHeaders: { 'X-XSRF-TOKEN': token } }))));
};
