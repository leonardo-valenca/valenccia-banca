import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';

import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';
import { SessionUser } from './models';

describe('authInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;
  let router: Router;

  const user: SessionUser = {
    id: '1',
    email: 'maria@example.com',
    name: 'Maria Silva',
    role: 'Attendant',
    storeName: 'Loja Centro',
  };

  function setup(authServiceStub: Partial<AuthService>) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: AuthService, useValue: authServiceStub },
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockResolvedValue(true);
  }

  function failingRefreshStub(authenticated: boolean) {
    const isAuthenticated = signal(authenticated);
    return {
      refreshOnce: () => throwError(() => new Error('refresh failed')),
      isAuthenticated,
      clearSession: vi.fn(() => isAuthenticated.set(false)),
    };
  }

  afterEach(() => {
    httpMock.verify();
  });

  it('sends every request with credentials', () => {
    setup({ refreshOnce: () => of(user) });

    httpClient.get('/api/authentication/me').subscribe();

    const req = httpMock.expectOne('/api/authentication/me');
    expect(req.request.withCredentials).toBe(true);
    req.flush(user);
  });

  it('does not refresh when an exempt endpoint returns 401', () => {
    const refreshOnce = vi.fn(() => of(user));
    setup({ refreshOnce });

    httpClient.post('/api/authentication/login', {}).subscribe({ error: () => undefined });

    httpMock
      .expectOne('/api/authentication/login')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(refreshOnce).not.toHaveBeenCalled();
  });

  it('retries the original request after a successful refresh', () => {
    setup({ refreshOnce: () => of(user) });

    let result: SessionUser | undefined;
    httpClient.get<SessionUser>('/api/users').subscribe((value) => (result = value));

    httpMock.expectOne('/api/users').flush(null, { status: 401, statusText: 'Unauthorized' });
    httpMock.expectOne('/api/users').flush(user);

    expect(result).toEqual(user);
  });

  it('ends an open session and goes to the login page when the refresh fails', () => {
    const stub = failingRefreshStub(true);
    setup(stub);

    let caught: unknown;
    httpClient.get('/api/users').subscribe({ error: (error: unknown) => (caught = error) });
    httpMock.expectOne('/api/users').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(caught).toBeInstanceOf(Error);
    expect(stub.clearSession).toHaveBeenCalledTimes(1);
    expect(router.navigateByUrl).toHaveBeenCalledWith('/login', {
      state: { sessionExpired: true },
    });
  });

  it('does not navigate when there was no open session, as on application startup', () => {
    const stub = failingRefreshStub(false);
    setup(stub);

    httpClient.get('/api/authentication/me').subscribe({ error: () => undefined });
    httpMock
      .expectOne('/api/authentication/me')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(stub.clearSession).not.toHaveBeenCalled();
    expect(router.navigateByUrl).not.toHaveBeenCalled();
  });
});
