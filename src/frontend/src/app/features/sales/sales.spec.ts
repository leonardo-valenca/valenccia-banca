import { registerLocaleData } from '@angular/common';
import localePt from '@angular/common/locales/pt';
import { LOCALE_ID } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';

import { Sales } from './sales';
import { SaleListItem, SalesService } from './sales.service';

describe('Sales', () => {
  // The page shows the browser's local time, so the instants come from local time and the
  // expected text holds on a machine in any time zone, such as the UTC runners of the CI.
  const sales: SaleListItem[] = [
    {
      id: 's2',
      number: 2,
      createdAtUtc: new Date(2026, 10, 15, 15, 10).toISOString(),
      customerId: null,
      customerName: null,
      operatorName: 'João Lima',
      paymentMethod: 'Cash',
      pieceCount: 1,
      total: 79.9,
      isCancelled: true,
    },
    {
      id: 's1',
      number: 1,
      createdAtUtc: new Date(2026, 10, 15, 14, 45).toISOString(),
      customerId: 'c1',
      customerName: 'Ana Souza',
      operatorName: 'João Lima',
      paymentMethod: 'Pix',
      pieceCount: 3,
      total: 239.7,
      isCancelled: false,
    },
  ];

  let fixture: ComponentFixture<Sales>;
  let component: Sales;
  let salesService: { search: ReturnType<typeof vi.fn> };

  beforeEach(async () => {
    salesService = {
      search: vi.fn(() => of({ items: sales, totalCount: 2, page: 1, pageSize: 20 })),
    };
    registerLocaleData(localePt);

    TestBed.configureTestingModule({
      imports: [Sales],
      providers: [
        provideRouter([]),
        { provide: LOCALE_ID, useValue: 'pt-BR' },
        { provide: SalesService, useValue: salesService },
      ],
    });

    fixture = TestBed.createComponent(Sales);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  function lastSearch() {
    return salesService.search.mock.calls.at(-1)?.[0];
  }

  it('lists the sales newest first, with the cancelled ones marked', () => {
    expect(lastSearch()).toEqual({
      search: '',
      customerId: null,
      from: null,
      to: null,
      page: 1,
      pageSize: 20,
    });

    const rows = Array.from(
      (fixture.nativeElement as HTMLElement).querySelectorAll('tbody tr'),
      (row) => Array.from(row.querySelectorAll('td'), (cell) => cell.textContent?.trim()),
    );
    expect(rows[0]).toEqual([
      '2',
      '15/11/2026 15:10',
      'Não identificado',
      'João Lima',
      'Dinheiro',
      '1',
      expect.stringMatching(/R\$\s79,90/),
      'Cancelada',
    ]);
    expect(rows[1][2]).toBe('Ana Souza');
    expect(rows[1][7]).toBe('');
  });

  it('counts the last day of the period whole and starts over on a new filter', () => {
    component['onPage']({ first: 20, rows: 20 });
    expect(lastSearch()).toEqual(expect.objectContaining({ page: 2 }));

    component['from'].setValue(new Date(2026, 10, 1));
    component['to'].setValue(new Date(2026, 10, 15));

    expect(lastSearch()).toEqual(
      expect.objectContaining({
        from: new Date(2026, 10, 1),
        to: new Date(2026, 10, 16),
        page: 1,
      }),
    );
  });
});
