import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { of } from 'rxjs';

import { StockMovements } from './stock-movements';
import { StockMovement, StockService } from './stock.service';

describe('StockMovements', () => {
  const adjustment: StockMovement = {
    id: 'm1',
    variantId: 'v1',
    productName: 'Camiseta Básica',
    color: 'Preto',
    size: 'M',
    sku: 'CAMBAS-PRE-M',
    type: 'Adjustment',
    quantity: -2,
    balanceAfter: 3,
    reason: 'Peça com defeito',
    saleId: null,
    saleNumber: null,
    importFileName: null,
    createdByName: 'Maria Silva',
    createdAtUtc: '2026-11-09T15:30:00Z',
  };

  let stockService: { movements: ReturnType<typeof vi.fn> };
  let harness: RouterTestingHarness;

  async function open(url: string): Promise<StockMovements> {
    registerLocaleData(localePt);
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: 'estoque/movimentacoes', component: StockMovements }]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: StockService, useValue: stockService },
      ],
    });

    harness = await RouterTestingHarness.create();
    const component = await harness.navigateByUrl(url, StockMovements);
    vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await harness.fixture.whenStable();
    return component;
  }

  function lastSearch() {
    return stockService.movements.mock.calls.at(-1)?.[0];
  }

  beforeEach(() => {
    stockService = {
      movements: vi.fn(() => of({ items: [adjustment], totalCount: 1, page: 1, pageSize: 20 })),
    };
  });

  it('shows the movements with type, signed quantity, author and reason', async () => {
    await open('/estoque/movimentacoes');

    expect(lastSearch()).toEqual(
      expect.objectContaining({ variantId: null, type: null, from: null, to: null, page: 1 }),
    );
    const text = harness.routeNativeElement?.textContent;
    expect(text).toContain('Ajuste');
    expect(text).toContain('-2');
    expect(text).toContain('Maria Silva');
    expect(text).toContain('Peça com defeito');
  });

  it('links a sale movement to its sale', async () => {
    stockService.movements.mockReturnValue(
      of({
        items: [
          { ...adjustment, type: 'Sale', quantity: -1, reason: null, saleId: 's1', saleNumber: 12 },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 20,
      }),
    );

    await open('/estoque/movimentacoes');

    const link = harness.routeNativeElement?.querySelector('a[href="/vendas/s1"]');
    expect(link?.textContent?.trim()).toBe('Venda nº 12');
    expect(harness.routeNativeElement?.textContent).toContain('Venda');
  });

  it('names the spreadsheet an import movement came from', async () => {
    stockService.movements.mockReturnValue(
      of({
        items: [
          {
            ...adjustment,
            type: 'Import',
            quantity: 3,
            reason: null,
            importFileName: 'planilha.csv',
          },
        ],
        totalCount: 1,
        page: 1,
        pageSize: 20,
      }),
    );

    await open('/estoque/movimentacoes');

    const text = harness.routeNativeElement?.textContent;
    expect(text).toContain('Importação');
    expect(text).toContain('Planilha planilha.csv');
  });

  it('shows only the variant it was opened from, until that filter is cleared', async () => {
    const component = await open('/estoque/movimentacoes?variantId=v1&sku=CAMBAS-PRE-M');

    expect(lastSearch()).toEqual(expect.objectContaining({ variantId: 'v1' }));
    expect(harness.routeNativeElement?.textContent).toContain('Mostrando apenas a variante');

    component['clearVariant']();

    expect(lastSearch()).toEqual(expect.objectContaining({ variantId: null }));
  });

  it('counts the last day of the period whole', async () => {
    const component = await open('/estoque/movimentacoes');

    component['from'].setValue(new Date(2026, 10, 1));
    component['to'].setValue(new Date(2026, 10, 9));

    expect(lastSearch()).toEqual(
      expect.objectContaining({ from: new Date(2026, 10, 1), to: new Date(2026, 10, 10), page: 1 }),
    );
  });

  it('does not search a period that ends before it starts', async () => {
    const component = await open('/estoque/movimentacoes');
    const calls = stockService.movements.mock.calls.length;

    component['to'].setValue(new Date(2026, 10, 1));
    component['from'].setValue(new Date(2026, 10, 9));

    expect(component['periodError']()).toContain('data final');
    expect(stockService.movements.mock.calls.length).toBe(calls + 1);
  });
});
