import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter } from '@angular/router';
import { MessageService } from 'primeng/api';
import { of } from 'rxjs';

import { AuthService } from '../../core/auth/auth.service';
import { CategoriesService } from '../categories/categories.service';
import { Stock, StockRow } from './stock';
import { StockProduct, StockService } from './stock.service';

describe('Stock', () => {
  const shirt: StockProduct = {
    id: 'p1',
    modelCode: 'CAMBAS',
    name: 'Camiseta Básica',
    categoryName: 'Camisetas',
    price: 79.9,
    isActive: true,
    variants: [
      {
        id: 'v1',
        color: 'Preto',
        size: 'P',
        sku: 'CAMBAS-PRE-P',
        isActive: true,
        stockQuantity: 5,
      },
      {
        id: 'v2',
        color: 'Preto',
        size: 'M',
        sku: 'CAMBAS-PRE-M',
        isActive: false,
        stockQuantity: 2,
      },
    ],
  };

  let fixture: ComponentFixture<Stock>;
  let component: Stock;
  let stockService: { search: ReturnType<typeof vi.fn> };

  async function render(isAdministrator: boolean, queryParams: Record<string, string> = {}) {
    stockService = {
      search: vi.fn(() => of({ items: [shirt], totalCount: 14, page: 1, pageSize: 10 })),
    };

    TestBed.configureTestingModule({
      imports: [Stock],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap(queryParams) } },
        },
        MessageService,
        { provide: StockService, useValue: stockService },
        {
          provide: CategoriesService,
          useValue: { list: () => of([{ id: 'c1', name: 'Camisetas', isActive: true }]) },
        },
        { provide: AuthService, useValue: { isAdministrator: signal(isAdministrator) } },
      ],
    });

    fixture = TestBed.createComponent(Stock);
    component = fixture.componentInstance;
    await fixture.whenStable();
  }

  beforeEach(() => render(true));

  /** The actions of the variant rows, leaving out the product link in each group header. */
  function buttonLabels(): (string | undefined)[] {
    return Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll(
        'tbody td:last-child button, tbody td:last-child a',
      ),
      (element) => element.textContent?.trim(),
    );
  }

  function row(id: string): StockRow {
    return component['rows']().find((candidate) => candidate.id === id)!;
  }

  it('shows the balance of each variant under its product', () => {
    expect(stockService.search).toHaveBeenLastCalledWith({
      search: '',
      categoryId: null,
      isActive: true,
      lowStock: false,
      page: 1,
      pageSize: 10,
    });

    const text = (fixture.nativeElement as HTMLElement).textContent;
    expect(text).toContain('Camiseta Básica');
    expect(text).toMatch(/CAMBAS-PRE-P\s*5/);
  });

  it('offers entries and adjustments to an administrator', () => {
    expect(buttonLabels()).toEqual(['Entrada', 'Ajuste', 'Histórico', 'Ajuste', 'Histórico']);
  });

  it('shows an attendant the balances and history, without entries or adjustments', async () => {
    TestBed.resetTestingModule();
    await render(false);

    expect((fixture.nativeElement as HTMLElement).textContent).toMatch(/CAMBAS-PRE-P\s*5/);
    expect(buttonLabels()).toEqual(['Histórico', 'Histórico']);
  });

  it('offers entries only for active variants of active products', () => {
    expect(component['canReceive'](row('v1'))).toBe(true);
    expect(component['canReceive'](row('v2'))).toBe(false);
    expect(component['canReceive']({ ...row('v1'), productIsActive: false })).toBe(false);
  });

  it('shows the new balance once a movement is recorded', () => {
    component['openMovement'](row('v1'), 'entry');

    component['onRecorded']({ movementId: 'm1', variantId: 'v1', stockQuantity: 9 });

    expect(row('v1').stockQuantity).toBe(9);
    expect(row('v2').stockQuantity).toBe(2);
  });

  it('asks for the page of products the paginator moves to, and starts over on a new filter', () => {
    component['onPage']({ first: 10, rows: 10 });
    expect(stockService.search).toHaveBeenLastCalledWith(expect.objectContaining({ page: 2 }));

    component['status'].setValue('all');
    expect(stockService.search).toHaveBeenLastCalledWith(
      expect.objectContaining({ isActive: null, page: 1 }),
    );
  });

  it('asks only for the active variants below the low stock limit', () => {
    component['status'].setValue('lowStock');

    expect(stockService.search).toHaveBeenLastCalledWith(
      expect.objectContaining({ isActive: true, lowStock: true, page: 1 }),
    );
  });

  it('opens on the low stock filter when the overview links to it', async () => {
    TestBed.resetTestingModule();
    await render(true, { situacao: 'estoque-baixo' });

    expect(component['status'].value).toBe('lowStock');
    expect(stockService.search).toHaveBeenLastCalledWith(
      expect.objectContaining({ lowStock: true }),
    );
  });
});
