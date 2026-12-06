import { HttpInterceptorFn } from '@angular/common/http';
import { InjectionToken, inject } from '@angular/core';

import { environment } from '../../environments/environment';

/** Where the API answers. Empty when the dev server forwards /api to it. */
export const API_BASE_URL = new InjectionToken<string>('API_BASE_URL', {
  providedIn: 'root',
  factory: () => environment.apiBaseUrl,
});

/** Lets services keep writing '/api/...' while production calls the API on its own subdomain. */
export const apiUrlInterceptor: HttpInterceptorFn = (req, next) => {
  const baseUrl = inject(API_BASE_URL);

  if (!baseUrl || !req.url.startsWith('/api/')) {
    return next(req);
  }

  return next(req.clone({ url: baseUrl + req.url }));
};
