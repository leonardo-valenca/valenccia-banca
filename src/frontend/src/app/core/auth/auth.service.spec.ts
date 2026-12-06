import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { AuthService } from './auth.service';
import { SessionUser } from './models';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  const administrator: SessionUser = {
    id: '11111111-1111-1111-1111-111111111111',
    email: 'maria@example.com',
    name: 'Maria Silva',
    role: 'Administrator',
    storeName: 'Loja Centro',
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });

    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  function logIn(user: SessionUser = administrator): void {
    service.login(user.email, 'StrongPass1!').subscribe();
    httpMock.expectOne('/api/authentication/login').flush(user);
  }

  it('starts unauthenticated', () => {
    expect(service.isAuthenticated()).toBe(false);
    expect(service.isAdministrator()).toBe(false);
  });

  it('login posts the credentials and keeps the session', () => {
    service.login(administrator.email, 'StrongPass1!').subscribe();

    const req = httpMock.expectOne('/api/authentication/login');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toEqual({ email: administrator.email, password: 'StrongPass1!' });
    req.flush(administrator);

    expect(service.currentUser()).toEqual(administrator);
  });

  it('knows whether the session belongs to an administrator', () => {
    logIn({ ...administrator, role: 'Attendant' });
    expect(service.isAdministrator()).toBe(false);

    logIn(administrator);
    expect(service.isAdministrator()).toBe(true);
  });

  it('loadSession keeps the user returned by /me', () => {
    service.loadSession().subscribe();

    httpMock.expectOne('/api/authentication/me').flush(administrator);

    expect(service.currentUser()).toEqual(administrator);
  });

  it('loadSession resolves to null instead of throwing when /me fails', () => {
    let resolvedValue: SessionUser | null | undefined;
    service.loadSession().subscribe((value) => (resolvedValue = value));

    httpMock
      .expectOne('/api/authentication/me')
      .flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(resolvedValue).toBeNull();
    expect(service.isAuthenticated()).toBe(false);
  });

  it('logout clears the session', () => {
    logIn();

    service.logout().subscribe();
    httpMock.expectOne('/api/authentication/logout').flush(null);

    expect(service.isAuthenticated()).toBe(false);
  });

  it('refreshOnce shares a single request among concurrent callers', () => {
    // Regression guard: two independent refreshes would make the server see a reused token
    // and end the whole session.
    let firstResult: SessionUser | undefined;
    let secondResult: SessionUser | undefined;

    service.refreshOnce().subscribe((value) => (firstResult = value));
    service.refreshOnce().subscribe((value) => (secondResult = value));

    httpMock.expectOne('/api/authentication/refresh').flush(administrator);

    expect(firstResult).toEqual(administrator);
    expect(secondResult).toEqual(administrator);
  });

  it('refreshOnce sends a new request once the previous one has settled', () => {
    service.refreshOnce().subscribe();
    httpMock.expectOne('/api/authentication/refresh').flush(administrator);

    service.refreshOnce().subscribe();
    httpMock.expectOne('/api/authentication/refresh').flush(administrator);
  });

  it('changePassword posts both passwords and clears the session', () => {
    logIn();

    service.changePassword('StrongPass1!', 'NewStrongPass1!').subscribe();

    const req = httpMock.expectOne('/api/authentication/change-password');
    expect(req.request.body).toEqual({
      currentPassword: 'StrongPass1!',
      newPassword: 'NewStrongPass1!',
    });
    req.flush(null);

    expect(service.isAuthenticated()).toBe(false);
  });

  it('resetPassword posts the link values with the new password and clears the session', () => {
    logIn();

    service.resetPassword(administrator.id, 'reset-token', 'NewStrongPass1!').subscribe();

    const req = httpMock.expectOne('/api/authentication/reset-password');
    expect(req.request.body).toEqual({
      userId: administrator.id,
      token: 'reset-token',
      newPassword: 'NewStrongPass1!',
    });
    req.flush(null);

    expect(service.isAuthenticated()).toBe(false);
  });
});
