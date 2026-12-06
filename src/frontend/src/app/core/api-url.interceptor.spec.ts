import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';

import { API_BASE_URL, apiUrlInterceptor } from './api-url.interceptor';

describe('apiUrlInterceptor', () => {
  function setup(baseUrl: string) {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([apiUrlInterceptor])),
        provideHttpClientTesting(),
        { provide: API_BASE_URL, useValue: baseUrl },
      ],
    });

    return {
      httpClient: TestBed.inject(HttpClient),
      httpMock: TestBed.inject(HttpTestingController),
    };
  }

  it('sends API requests to the configured address', () => {
    const { httpClient, httpMock } = setup('https://api.valenccia.com');

    httpClient.get('/api/sales?page=1').subscribe();

    httpMock.expectOne('https://api.valenccia.com/api/sales?page=1');
    httpMock.verify();
  });

  it('keeps requests relative when no address is configured', () => {
    const { httpClient, httpMock } = setup('');

    httpClient.get('/api/sales').subscribe();

    httpMock.expectOne('/api/sales');
    httpMock.verify();
  });

  it('leaves other requests alone', () => {
    const { httpClient, httpMock } = setup('https://api.valenccia.com');

    httpClient.get('/assets/logo.svg').subscribe();

    httpMock.expectOne('/assets/logo.svg');
    httpMock.verify();
  });
});
