import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { csrfInterceptor } from './csrf.interceptor';

describe('csrfInterceptor', () => {
  let httpClient: HttpClient;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([csrfInterceptor])),
        provideHttpClientTesting(),
      ],
    });

    httpClient = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('fetches the token once and sends it on every state changing request', () => {
    httpClient.post('/api/sales', {}).subscribe();
    httpMock.expectOne('/api/csrf-token').flush({ token: 'ABC123' });

    const firstPost = httpMock.expectOne('/api/sales');
    expect(firstPost.request.headers.get('X-XSRF-TOKEN')).toBe('ABC123');
    firstPost.flush({});

    httpClient.delete('/api/customers/1').subscribe();
    httpMock.expectNone('/api/csrf-token');
    expect(httpMock.expectOne('/api/customers/1').request.headers.get('X-XSRF-TOKEN')).toBe(
      'ABC123',
    );
  });

  it('shares one token request among requests sent at the same time', () => {
    httpClient.post('/api/authentication/login', {}).subscribe();
    httpClient.put('/api/products/1', {}).subscribe();

    httpMock.expectOne('/api/csrf-token').flush({ token: 'ABC123' });

    expect(
      httpMock.expectOne('/api/authentication/login').request.headers.get('X-XSRF-TOKEN'),
    ).toBe('ABC123');
    expect(httpMock.expectOne('/api/products/1').request.headers.get('X-XSRF-TOKEN')).toBe(
      'ABC123',
    );
  });

  it('fails the request when the token cannot be fetched, and tries again on the next one', () => {
    let failure: unknown;
    httpClient.post('/api/sales', {}).subscribe({ error: (error: unknown) => (failure = error) });
    httpMock
      .expectOne('/api/csrf-token')
      .flush(null, { status: 503, statusText: 'Service Unavailable' });

    expect(failure).toBeDefined();
    httpMock.expectNone('/api/sales');

    httpClient.post('/api/sales', {}).subscribe();
    httpMock.expectOne('/api/csrf-token').flush({ token: 'DEF456' });
    expect(httpMock.expectOne('/api/sales').request.headers.get('X-XSRF-TOKEN')).toBe('DEF456');
  });

  it('leaves reads alone', () => {
    httpClient.get('/api/sales').subscribe();

    httpMock.expectNone('/api/csrf-token');
    expect(httpMock.expectOne('/api/sales').request.headers.has('X-XSRF-TOKEN')).toBe(false);
  });

  it('never sends the token outside the API', () => {
    httpClient.post('https://example.com/collect', {}).subscribe();

    httpMock.expectNone('/api/csrf-token');
    expect(
      httpMock.expectOne('https://example.com/collect').request.headers.has('X-XSRF-TOKEN'),
    ).toBe(false);
  });
});
