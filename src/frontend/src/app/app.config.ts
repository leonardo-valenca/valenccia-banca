import { registerLocaleData } from '@angular/common';
import {
  provideHttpClient,
  withInterceptors,
  withNoXsrfProtection,
  withXhr,
} from '@angular/common/http';
import localePt from '@angular/common/locales/pt';
import {
  ApplicationConfig,
  inject,
  LOCALE_ID,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
} from '@angular/core';
import { provideRouter } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { providePrimeNG } from 'primeng/config';

import { routes } from './app.routes';
import { apiUrlInterceptor } from './core/api-url.interceptor';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AuthService } from './core/auth/auth.service';
import { csrfInterceptor } from './core/auth/csrf.interceptor';
import { PRIMENG_PT_BR } from './core/primeng-pt-br';
import { ValencciaPreset } from './theme';

// Replaced at build time. angular.json leaves it empty, which makes PrimeNG show its license notice,
// and the Vercel build passes the key from its PRIMEUI_LICENSE environment variable.
declare const PRIMEUI_LICENSE: string;

registerLocaleData(localePt);

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideRouter(routes),
    provideHttpClient(
      withXhr(),
      // Angular's own protection reads the token from a cookie, which the API's subdomain keeps
      // out of reach. csrfInterceptor sends it instead.
      withNoXsrfProtection(),
      withInterceptors([csrfInterceptor, authInterceptor, apiUrlInterceptor]),
    ),
    { provide: LOCALE_ID, useValue: 'pt-BR' },
    providePrimeNG({
      theme: {
        preset: ValencciaPreset,
        options: {
          // The application has a light theme only, and nothing adds this class.
          darkModeSelector: '.app-dark',
          cssLayer: { name: 'primeng', order: 'theme, base, primeng' },
        },
      },
      translation: PRIMENG_PT_BR,
      license: PRIMEUI_LICENSE,
    }),
    MessageService,
    ConfirmationService,
    // Restores the session from the access token cookie, if any, before the router evaluates
    // any guard.
    provideAppInitializer(() => inject(AuthService).loadSession()),
  ],
};
