import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID, signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { CategoriesService } from '../categories/categories.service';
import { Products } from './products';
import { ProductsService } from './products.service';

describe('Products', () => {
  let fixture: ComponentFixture<Products>;
  let component: Products;
  let productsService: { search: ReturnType<typeof vi.fn> };

  async function render(isAdministrator: boolean) {
    productsService = {
      search: vi.fn(() =>
        of({
          items: [
            {
              id: 'p1',
              modelCode: 'CAM001',
              name: 'Camiseta Básica',
              categoryName: 'Camisetas',
              price: 79.9,
              isActive: true,
              variantCount: 6,
            },
          ],
          totalCount: 41,
          page: 1,
          pageSize: 20,
        }),
      ),
    };

    // As in app.config.ts, so prices are formatted the way users see them.
    registerLocaleData(localePt);

    TestBed.configureTestingModule({
      imports: [Products],
      providers: [
        provideRouter([]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: ProductsService, useValue: productsService },
        {
          provide: CategoriesService,
          useValue: { list: () => of([{ id: 'c1', name: 'Camisetas', isActive: true }]) },
        },
        { provide: AuthService, useValue: { isAdministrator: signal(isAdministrator) } },
      ],
    });

    fixture = TestBed.createComponent(Products);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  beforeEach(() => render(true));

  function lastSearch() {
    return productsService.search.mock.calls.at(-1)?.[0];
  }

  it('shows the first page of active products with the price in reais', () => {
    expect(lastSearch()).toEqual({
      search: '',
      categoryId: null,
      isActive: true,
      page: 1,
      pageSize: 20,
    });

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Camiseta Básica');
    expect(text).toContain('CAM001');
    expect(text).toMatch(/R\$\s79,90/);
    expect(text).toContain('Novo produto');
  });

  it('does not offer a new product to an attendant', async () => {
    TestBed.resetTestingModule();
    await render(false);

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Camiseta Básica');
    expect(text).not.toContain('Novo produto');
  });

  it('asks for the page the table moves to', () => {
    component['onPage']({ first: 40, rows: 20 });

    expect(lastSearch()).toEqual(expect.objectContaining({ page: 3 }));
  });

  it('goes back to the first page when a filter changes', () => {
    component['onPage']({ first: 20, rows: 20 });

    component['status'].setValue('all');
    component['categoryId'].setValue('c1');

    expect(lastSearch()).toEqual(
      expect.objectContaining({ isActive: null, categoryId: 'c1', page: 1 }),
    );
  });
});
