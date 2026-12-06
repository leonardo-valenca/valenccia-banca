import { TestBed } from '@angular/core/testing';
import { provideRouter, Router, UrlTree } from '@angular/router';

import { adminGuard } from './admin.guard';
import { AuthService } from './auth.service';

describe('adminGuard', () => {
  function runGuard(isAdministrator: boolean) {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        { provide: AuthService, useValue: { isAdministrator: () => isAdministrator } },
      ],
    });

    return TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));
  }

  it('allows administrators', () => {
    expect(runGuard(true)).toBe(true);
  });

  it('sends attendants back to the home page', () => {
    const result = runGuard(false);

    expect(result).toBeInstanceOf(UrlTree);
    expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/');
  });
});
